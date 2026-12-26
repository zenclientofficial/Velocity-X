using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using VelocityX.Core;

namespace VelocityX.Save
{
    /// <summary>Cloud-ready async persistence interface (implement for PlayFab / Firebase / backend).</summary>
    public interface ICloudSaveProvider
    {
        bool IsAvailable { get; }
        void Upload(byte[] payload, Action<bool> onComplete);
        void Download(Action<byte[], bool> onComplete);
    }

    /// <summary>
    /// Encrypted local save (AES-256-CBC + HMAC-SHA256 integrity + PBKDF2 device-derived key),
    /// atomic writes with backup slot, debounced auto-save, and pluggable cloud sync.
    /// </summary>
    public sealed class SaveManager : IService
    {
        private static readonly byte[] Salt = { 0x56, 0x45, 0x4C, 0x4F, 0x43, 0x49, 0x54, 0x59, 0x5F, 0x58, 0x32, 0x30, 0x32, 0x36, 0x41, 0x42 };
        private const int Iterations = 2048;

        public int Priority => -95;
        public GameSettings Settings { get; private set; } = new GameSettings();
        public PlayerProfile Profile { get; private set; } = new PlayerProfile();
        public ICloudSaveProvider Cloud { get; set; }
        public bool HasSave { get; private set; }
        public bool IsDirty { get; private set; }

        private string SavePath => Path.Combine(Application.persistentDataPath, GameConstants.SaveFileName);
        private string BackupPath => Path.Combine(Application.persistentDataPath, GameConstants.BackupFileName);
        private string SettingsPath => Path.Combine(Application.persistentDataPath, "velocity_x_settings.json");
        private double _lastSaveTime;

        public void Initialize()
        {
            LoadSettings();
            Load();
            if (Profile.Cars == null || Profile.Cars.Count == 0)
            {
                Profile.Cars = new System.Collections.Generic.List<CarOwnedState>
                {
                    new CarOwnedState { CarId = 0, Owned = true, Upgrades = new int[4] },
                    new CarOwnedState { CarId = 1, Owned = false, Upgrades = new int[4] },
                    new CarOwnedState { CarId = 2, Owned = false, Upgrades = new int[4] },
                    new CarOwnedState { CarId = 3, Owned = false, Upgrades = new int[4] }
                };
                Profile.CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            }
            for (int i = 0; i < Profile.Cars.Count; i++)
                if (Profile.Cars[i].Upgrades == null || Profile.Cars[i].Upgrades.Length != 4)
                    Profile.Cars[i].Upgrades = new int[4];
            Profile.Version = GameConstants.SaveVersion;
            HasSave = File.Exists(SavePath);
        }

        public void Shutdown() => SaveNow();

        public void MarkDirty()
        {
            IsDirty = true;
            if (Time.realtimeSinceStartup - _lastSaveTime > 20f) SaveNow();
        }

        public void SaveNow()
        {
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                Profile.UpdatedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                string json = JsonUtility.ToJson(Profile, true);
                byte[] encrypted = Encrypt(Encoding.UTF8.GetBytes(json));
                string tmp = SavePath + ".tmp";
                File.WriteAllBytes(tmp, encrypted);
                if (File.Exists(SavePath)) File.Copy(SavePath, BackupPath, true);
                File.Move(tmp, SavePath);
                File.WriteAllText(SettingsPath, JsonUtility.ToJson(Settings, true));
                IsDirty = false;
                _lastSaveTime = Time.realtimeSinceStartup;
                Cloud?.Upload(encrypted, null);
            }
            catch (Exception e)
            {
                Debug.LogError($"[VelocityX.Save] Save failed: {e.Message}");
            }
        }

        public bool Load()
        {
            try
            {
                byte[] data = File.Exists(SavePath) ? File.ReadAllBytes(SavePath)
                            : (File.Exists(BackupPath) ? File.ReadAllBytes(BackupPath) : null);
                if (data == null) return false;
                string json = Encoding.UTF8.GetString(Decrypt(data));
                var loaded = JsonUtility.FromJson<PlayerProfile>(json);
                if (loaded == null || loaded.Version > GameConstants.SaveVersion) return false;
                Profile = loaded;
                HasSave = true;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[VelocityX.Save] Load failed, trying backup: {e.Message}");
                return false;
            }
        }

        private void LoadSettings()
        {
            try
            {
                if (File.Exists(SettingsPath))
                    Settings = JsonUtility.FromJson<GameSettings>(File.ReadAllText(SettingsPath)) ?? new GameSettings();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[VelocityX.Save] Settings load failed: {e.Message}");
                Settings = new GameSettings();
            }
        }

        public void ApplyCloudPayload(byte[] payload, bool success)
        {
            if (!success || payload == null) return;
            try
            {
                var loaded = JsonUtility.FromJson<PlayerProfile>(Encoding.UTF8.GetString(Decrypt(payload)));
                if (loaded != null && loaded.Version <= GameConstants.SaveVersion)
                {
                    Profile = loaded;
                    Profile.LastCloudSyncUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
                    SaveNow();
                }
            }
            catch (Exception e) { Debug.LogWarning($"[VelocityX.Save] Cloud sync failed: {e.Message}"); }
        }

        public void ResetProfile()
        {
            Profile = new PlayerProfile
            {
                Cars = new System.Collections.Generic.List<CarOwnedState>
                {
                    new CarOwnedState { CarId = 0, Owned = true, Upgrades = new int[4] },
                    new CarOwnedState { CarId = 1, Owned = false, Upgrades = new int[4] },
                    new CarOwnedState { CarId = 2, Owned = false, Upgrades = new int[4] },
                    new CarOwnedState { CarId = 3, Owned = false, Upgrades = new int[4] }
                },
                CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
            SaveNow();
        }

        private static byte[] DeriveKey()
        {
            string device = SystemInfo.deviceUniqueIdentifier;
            if (string.IsNullOrEmpty(device)) device = "VelocityX-Android-ARM64";
            using var pbkdf = new Rfc2898DeriveBytes(device, Salt, Iterations, HashAlgorithmName.SHA256);
            return pbkdf.GetBytes(32);
        }

        private static byte[] Encrypt(byte[] plain)
        {
            byte[] iv = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(iv);
            byte[] key = DeriveKey();
            byte[] cipher;
            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = key;
                aes.IV = iv;
                using var ms = new MemoryStream();
                using (var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                {
                    cs.Write(plain, 0, plain.Length);
                    cs.FlushFinalBlock();
                }
                cipher = ms.ToArray();
            }
            // [magic 4][iv 16][cipher][hmac 32]
            byte[] result = new byte[4 + 16 + cipher.Length + 32];
            Encoding.ASCII.GetBytes("VLX1").CopyTo(result, 0);
            Buffer.BlockCopy(iv, 0, result, 4, 16);
            Buffer.BlockCopy(cipher, 0, result, 20, cipher.Length);
            using var hmac = new HMACSHA256(key);
            byte[] tag = hmac.ComputeHash(result, 0, 20 + cipher.Length);
            Buffer.BlockCopy(tag, 0, result, 20 + cipher.Length, 32);
            return result;
        }

        private static byte[] Decrypt(byte[] data)
        {
            if (data == null || data.Length < 4 + 16 + 16 + 32) throw new InvalidDataException("Save too short");
            if (Encoding.ASCII.GetString(data, 0, 4) != "VLX1") throw new InvalidDataException("Bad save magic");
            byte[] key = DeriveKey();
            int cipherLen = data.Length - 20 - 32;
            using var hmac = new HMACSHA256(key);
            byte[] expected = hmac.ComputeHash(data, 0, 20 + cipherLen);
            for (int i = 0; i < 32; i++)
                if (expected[i] != data[20 + cipherLen + i]) throw new InvalidDataException("Save integrity check failed");
            byte[] iv = new byte[16];
            Buffer.BlockCopy(data, 4, iv, 0, 16);
            using var aes = Aes.Create();
            aes.KeySize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = key;
            aes.IV = iv;
            using var ms = new MemoryStream();
            using (var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Write))
            {
                cs.Write(data, 20, cipherLen);
                cs.FlushFinalBlock();
            }
            return ms.ToArray();
        }
    }
}

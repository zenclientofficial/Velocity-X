using UnityEngine;

namespace VelocityX.Audio
{
    [CreateAssetMenu(fileName = "AudioBank", menuName = "VelocityX/Audio Bank")]
    public sealed class AudioBankConfig : ScriptableObject
    {
        public string BankId = "main";
        public float MasterVolume = 0.85f;
        public float SfxVolume = 0.9f;
        public float EngineVolume = 0.8f;
        public float MusicVolume = 0.45f;
        public float DuckAmount = 0.45f;
        public string MusicTheme = "HorizonDrive";
    }
}

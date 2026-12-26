#!/usr/bin/env python3
"""
VELOCITY X deterministic asset generator.
Generates .meta GUIDs, Unity 6 scene YAML, prefab YAML, material YAML,
ASTC-ready procedural textures, ProjectSettings/EditorBuildSettings.asset,
and updates package lock-free manifest checks.

All GUIDs are derived from the project-relative asset path (md5[:32]) so
references between scripts, scenes, prefabs and materials always match.
"""
import hashlib
import math
import os
import struct
import zlib

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def guid(rel):
    return hashlib.md5(("VelocityX/" + rel).encode("utf-8")).hexdigest()[:32]


def write(path, content):
    full = os.path.join(ROOT, path)
    os.makedirs(os.path.dirname(full), exist_ok=True)
    with open(full, "w", encoding="utf-8", newline="\n") as f:
        f.write(content)


def write_bytes(path, data):
    full = os.path.join(ROOT, path)
    os.makedirs(os.path.dirname(full), exist_ok=True)
    with open(full, "wb") as f:
        f.write(data)


# ---------------------------------------------------------------------------
# PNG encoder (stdlib only)
# ---------------------------------------------------------------------------
def png_chunk(tag, data):
    return (struct.pack(">I", len(data)) + tag + data +
            struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF))


def write_png(path, w, h, pixel_fn):
    raw = bytearray()
    for y in range(h):
        raw.append(0)  # filter: None
        for x in range(w):
            r, g, b, a = pixel_fn(x, y)
            raw.extend((int(r) & 255, int(g) & 255, int(b) & 255, int(a) & 255))
    ihdr = struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)
    data = (b"\x89PNG\r\n\x1a\n" + png_chunk(b"IHDR", ihdr) +
            png_chunk(b"IDAT", zlib.compress(bytes(raw), 9)) + png_chunk(b"IEND", b""))
    write_bytes(path, data)


def noise(x, y, seed=1):
    n = (x * 374761393 + y * 668265263 + seed * 1442695041) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFFFF) / 16777215.0


def generate_textures():
    tdir = "Assets/_Project/Textures"
    write_png(f"{tdir}/T_Asphalt_Albedo.png", 256, 256,
              lambda x, y: (v := int(28 + noise(x, y, 3) * 26), v, v + 3, 255))
    write_png(f"{tdir}/T_Asphalt_Normal.png", 256, 256,
              lambda x, y: (int(120 + noise(x, y, 9) * 16), int(120 + noise(x + 3, y, 9) * 16), 255, 255))
    write_png(f"{tdir}/T_Road_Lanes.png", 256, 256,
              lambda x, y: (230, 230, 225, 255) if (x % 64 < 6 and y % 128 < 72) else (34, 35, 38, 255))
    write_png(f"{tdir}/T_Paint_Flake.png", 128, 128,
              lambda x, y: (int(120 + noise(x, y, 21) * 110),) * 3 + (255,))
    write_png(f"{tdir}/T_Building_Facade.png", 256, 256,
              lambda x, y: ((255, 210, 130, 255) if (x % 32 in range(6, 24) and y % 40 in range(8, 28)
                                                    and noise(x // 32, y // 40, 7) > 0.45)
                            else (62, 66, 74, 255)))
    write_png(f"{tdir}/T_Ground_Grass.png", 256, 256,
              lambda x, y: (int(38 + noise(x, y, 11) * 34), int(72 + noise(x, y, 13) * 45),
                            int(28 + noise(x, y, 17) * 20), 255))
    write_png(f"{tdir}/T_Skid_Alpha.png", 128, 128,
              lambda x, y: (18, 18, 20, int(120 + noise(x, y, 5) * 100)))
    write_png(f"{tdir}/T_UI_SpeedRing.png", 256, 256,
              lambda x, y: ((5, 220, 255, 255) if abs(math.hypot(x - 128, y - 128) - 104) < 7
                            else (10, 16, 24, 0)))


# ---------------------------------------------------------------------------
# .meta generation
# ---------------------------------------------------------------------------
def meta_for(rel, is_folder=False):
    g = guid(rel)
    if is_folder:
        return ("fileFormatVersion: 2\n"
                f"guid: {g}\n"
                "folderAsset: yes\n"
                "DefaultImporter:\n"
                "  externalObjects: {}\n"
                "  userData: \n"
                "  assetBundleName: \n"
                "  assetBundleVariant: \n")
    ext = os.path.splitext(rel)[1].lower()
    if ext == ".cs":
        return ("fileFormatVersion: 2\n"
                f"guid: {g}\n"
                "MonoImporter:\n"
                "  externalObjects: {}\n"
                "  serializedVersion: 2\n"
                "  defaultReferences: []\n"
                "  executionOrder: 0\n"
                "  icon: {instanceID: 0}\n"
                "  userData: \n"
                "  assetBundleName: \n"
                "  assetBundleVariant: \n")
    if ext == ".shader":
        return ("fileFormatVersion: 2\n"
                f"guid: {g}\n"
                "ShaderImporter:\n"
                "  externalObjects: {}\n"
                "  defaultTextures: []\n"
                "  nonModifiableTextures: []\n"
                "  userData: \n"
                "  assetBundleName: \n"
                "  assetBundleVariant: \n")
    if ext == ".png":
        return ("fileFormatVersion: 2\n"
                f"guid: {g}\n"
                "TextureImporter:\n"
                "  internalIDToNameTable: []\n"
                "  externalObjects: {}\n"
                "  serializedVersion: 13\n"
                "  mipmaps:\n"
                "    mipMapMode: 0\n"
                "    enableMipMap: 1\n"
                "    sRGBTexture: 1\n"
                "    linearTexture: 0\n"
                "    fadeOut: 0\n"
                "    borderMipMap: 0\n"
                "    mipMapsPreserveCoverage: 0\n"
                "    alphaTestReferenceValue: 0.5\n"
                "    mipMapFadeDistanceStart: 1\n"
                "    mipMapFadeDistanceEnd: 3\n"
                "  bumpmap:\n"
                "    convertToNormalMap: 0\n"
                "    externalNormalMap: 0\n"
                "    heightScale: 0.25\n"
                "    normalMapFilter: 0\n"
                "  isReadable: 0\n"
                "  streamingMipmaps: 1\n"
                "  grayScaleToAlpha: 0\n"
                "  generateCubemap: 6\n"
                "  cubemapConvolution: 0\n"
                "  seamlessCubemap: 0\n"
                "  textureFormat: -1\n"
                "  textureSettings:\n"
                "    serializedVersion: 2\n"
                "    filterMode: 1\n"
                "    aniso: 4\n"
                "    mipBias: 0\n"
                "    wrapU: 0\n"
                "    wrapV: 0\n"
                "    wrapW: 0\n"
                "  nPOTScale: 0\n"
                "  lightmap: 0\n"
                "  compressionQuality: 50\n"
                "  spriteMode: 0\n"
                "  alphaIsTransparency: 1\n"
                "  spriteExtrude: 1\n"
                "  spriteMeshType: 1\n"
                "  platformSettings:\n"
                "  - serializedVersion: 3\n"
                "    buildTarget: Android\n"
                "    maxTextureSize: 1024\n"
                "    resizeLimit: 0\n"
                "    textureFormat: -1\n"
                "    textureCompression: 1\n"
                "    crunchedCompression: 0\n"
                "    allowsAlphaSplitting: 0\n"
                "    overridden: 0\n"
                "    androidETC2FallbackOverride: 0\n"
                "    forceMaximumCompressionQuality_BC6H_BC7: 0\n"
                "  spriteSheet:\n"
                "    serializedVersion: 2\n"
                "    sprites: []\n"
                "    outline: []\n"
                "    physicsShape: []\n"
                "    bones: []\n"
                "    spriteID: \n"
                "    internalID: 0\n"
                "    vertices: []\n"
                "    indices: \n"
                "    edges: []\n"
                "    weights: []\n"
                "  spritePackingTag: \n"
                "  userData: \n"
                "  assetBundleName: \n"
                "  assetBundleVariant: \n")
    if ext in (".json", ".inputactions", ".asset", ".mat", ".prefab", ".unity", ".txt"):
        return ("fileFormatVersion: 2\n"
                f"guid: {g}\n"
                "DefaultImporter:\n"
                "  externalObjects: {}\n"
                "  userData: \n"
                "  assetBundleName: \n"
                "  assetBundleVariant: \n")
    return ("fileFormatVersion: 2\n"
            f"guid: {g}\n"
            "DefaultImporter:\n"
            "  externalObjects: {}\n"
            "  userData: \n"
            "  assetBundleName: \n"
            "  assetBundleVariant: \n")


def generate_metas():
    skip_dirs = {"Library", "Temp", "Obj", "Builds", "Logs", "UserSettings", ".vs"}
    for base, dirs, files in os.walk(os.path.join(ROOT, "Assets")):
        dirs[:] = [d for d in dirs if d not in skip_dirs]
        for d in dirs:
            rel = os.path.relpath(os.path.join(base, d), ROOT).replace("\\", "/")
            mp = os.path.join(base, d, d + ".meta")
            if not os.path.exists(mp):
                write_bytes(mp, meta_for(rel, True).encode("utf-8"))
        for f in files:
            if f.endswith(".meta"):
                continue
            rel = os.path.relpath(os.path.join(base, f), ROOT).replace("\\", "/")
            mp = os.path.join(base, f + ".meta")
            if not os.path.exists(mp):
                write_bytes(mp, meta_for(rel).encode("utf-8"))
    for d in ("Packages", "ProjectSettings"):
        for f in os.listdir(os.path.join(ROOT, d)):
            if f.endswith(".meta"):
                continue
            rel = f"{d}/{f}"
            mp = os.path.join(ROOT, d, f + ".meta")
            if not os.path.exists(mp) and f != "manifest.json":
                write_bytes(mp, meta_for(rel).encode("utf-8"))


# ---------------------------------------------------------------------------
# YAML builders
# ---------------------------------------------------------------------------
class SceneBuilder:
    def __init__(self):
        self.next_id = 100
        self.docs = []

    def fid(self):
        v = self.next_id
        self.next_id += 1
        return v

    def header(self):
        return """%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!29 &1
OcclusionCullingSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_OcclusionBakeSettings:
    smallestOccluder: 5
    smallestHole: 0.25
    backfaceThreshold: 100
  m_SceneGUID: 00000000000000000000000000000000
  m_OcclusionCullingData: {fileID: 0}
--- !u!104 &2
RenderSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 10
  m_Fog: 1
  m_FogColor: {r: 0.62, g: 0.74, b: 0.88, a: 1}
  m_FogMode: 3
  m_FogDensity: 0.0012
  m_LinearFogStart: 0
  m_LinearFogEnd: 300
  m_AmbientSkyColor: {r: 0.42, g: 0.52, b: 0.65, a: 1}
  m_AmbientEquatorColor: {r: 0.28, g: 0.33, b: 0.40, a: 1}
  m_AmbientGroundColor: {r: 0.16, g: 0.18, b: 0.20, a: 1}
  m_AmbientIntensity: 1
  m_AmbientMode: 0
  m_SkyboxMaterial: {fileID: 0}
  m_Sun: {fileID: 0}
  m_DefaultReflectionMode: 0
  m_DefaultReflectionResolution: 128
  m_ReflectionBounces: 1
  m_ReflectionIntensity: 1
--- !u!157 &3
LightmapSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 12
  m_GIWorkflowMode: 1
  m_GISettings:
    serializedVersion: 2
    m_BounceScale: 1
    m_IndirectOutputScale: 1
    m_AlbedoBoost: 1
    m_EnvironmentLightingMode: 0
    m_EnableBakedLightmaps: 1
    m_EnableRealtimeLightmaps: 0
  m_LightingDataAsset: {fileID: 0}
  m_UseShadowmask: 1
--- !u!196 &4
NavMeshSettings:
  serializedVersion: 2
  m_ObjectHideFlags: 0
  m_BuildSettings:
    serializedVersion: 3
    agentTypeID: 0
    agentRadius: 0.5
    agentHeight: 2
    agentSlope: 45
    agentClimb: 0.4
    ledgeDropHeight: 0
    maxJumpAcrossDistance: 0
    minRegionArea: 2
    manualCellSize: 0
    cellSize: 0.16666667
    manualTileSize: 0
    tileSize: 256
    accuratePlacement: 0
  m_NavMeshData: {fileID: 0}
"""

    def gameobject(self, name, layer=0, tag="Untagged", components=()):
        go = self.fid()
        tr = self.fid()
        comps = list(components)
        children = []
        doc = (f"--- !u!1 &{go}\nGameObject:\n"
               "  m_ObjectHideFlags: 0\n"
               "  m_CorrespondingSourceObject: {fileID: 0}\n"
               "  m_PrefabInstance: {fileID: 0}\n"
               "  m_PrefabAsset: {fileID: 0}\n"
               "  serializedVersion: 6\n"
               f"  m_Component:\n"
               f"  - component: {{fileID: {tr}}}\n")
        for cid, _ in comps:
            doc += f"  - component: {{fileID: {cid}}}\n"
        doc += (f"  m_Layer: {layer}\n"
                f"  m_Name: {name}\n"
                f"  m_TagString: {tag}\n"
                "  m_Icon: {fileID: 0}\n"
                "  m_NavMeshLayer: 0\n"
                "  m_StaticEditorFlags: 0\n"
                "  m_IsActive: 1\n")
        self.docs.append(doc)
        self.docs.append(self.transform(tr, go, children))
        return go, tr, comps

    def transform(self, tid, go, children=(), pos=(0, 0, 0), rot=(0, 0, 0, 1), scale=(1, 1, 1)):
        ch = "".join(f"  - {{fileID: {c}}}\n" for c in children)
        return (f"--- !u!4 &{tid}\nTransform:\n"
                "  m_ObjectHideFlags: 0\n"
                "  m_CorrespondingSourceObject: {fileID: 0}\n"
                "  m_PrefabInstance: {fileID: 0}\n"
                "  m_PrefabAsset: {fileID: 0}\n"
                f"  m_GameObject: {{fileID: {go}}}\n"
                "  serializedVersion: 2\n"
                f"  m_LocalRotation: {{x: {rot[0]}, y: {rot[1]}, z: {rot[2]}, w: {rot[3]}}}\n"
                f"  m_LocalPosition: {{x: {pos[0]}, y: {pos[1]}, z: {pos[2]}}}\n"
                f"  m_LocalScale: {{x: {scale[0]}, y: {scale[1]}, z: {scale[2]}}}\n"
                f"  m_Children:\n{ch}"
                "  m_Father: {fileID: 0}\n"
                "  m_RootOrder: 0\n"
                "  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}\n")

    def mono(self, go, script_rel, fields=""):
        cid = self.fid()
        g = guid("Assets/" + script_rel)
        return (f"--- !u!114 &{cid}\nMonoBehaviour:\n"
                "  m_ObjectHideFlags: 0\n"
                "  m_CorrespondingSourceObject: {fileID: 0}\n"
                "  m_PrefabInstance: {fileID: 0}\n"
                "  m_PrefabAsset: {fileID: 0}\n"
                f"  m_GameObject: {{fileID: {go}}}\n"
                "  m_Enabled: 1\n"
                "  m_EditorHideFlags: 0\n"
                f"  m_Script: {{fileID: 11500000, guid: {g}, type: 3}}\n"
                "  m_Name: \n"
                "  m_EditorClassIdentifier: \n"
                + fields), cid

    def camera(self, go, pos, rot_euler, fov=64):
        cid = self.fid()
        rx, ry, rz = [math.radians(a) * 0.5 for a in rot_euler]
        qx = math.sin(rx) * math.cos(ry) * math.cos(rz) - math.cos(rx) * math.sin(ry) * math.sin(rz)
        qy = math.cos(rx) * math.sin(ry) * math.cos(rz) + math.sin(rx) * math.cos(ry) * math.sin(rz)
        qz = math.cos(rx) * math.cos(ry) * math.sin(rz) - math.sin(rx) * math.sin(ry) * math.cos(rz)
        qw = math.cos(rx) * math.cos(ry) * math.cos(rz) + math.sin(rx) * math.sin(ry) * math.sin(rz)
        doc = (f"--- !u!20 &{cid}\nCamera:\n"
               "  m_ObjectHideFlags: 0\n"
               "  m_CorrespondingSourceObject: {fileID: 0}\n"
               "  m_PrefabInstance: {fileID: 0}\n"
               "  m_PrefabAsset: {fileID: 0}\n"
               f"  m_GameObject: {{fileID: {go}}}\n"
               "  m_Enabled: 1\n"
               "  serializedVersion: 2\n"
               "  m_ClearFlags: 1\n"
               "  m_BackGroundColor: {r: 0.19, g: 0.29, b: 0.47, a: 0}\n"
               "  m_projectionMatrixMode: 1\n"
               "  m_GateFitMode: 2\n"
               "  m_FOVAxisMode: 0\n"
               f"  m_FieldOfView: {fov}\n"
               "  m_NearClipPlane: 0.25\n"
               "  m_FarClipPlane: 900\n"
               "  m_Orthographic: 0\n"
               "  m_OrthographicSize: 10\n"
               "  m_Depth: -1\n"
               "  m_CullingMask:\n    serializedVersion: 2\n    m_Bits: 4294967295\n"
               "  m_RenderingPath: -1\n"
               "  m_TargetTexture: {fileID: 0}\n"
               "  m_HDR: 1\n"
               "  m_AllowMSAA: 0\n"
               "  m_AllowDynamicResolution: 0\n"
               "  m_OcclusionCulling: 1\n"
               "  m_StereoConvergence: 10\n"
               "  m_StereoSeparation: 0.022\n")
        return doc, cid

    def light(self, go):
        cid = self.fid()
        doc = (f"--- !u!108 &{cid}\nLight:\n"
                         "  m_ObjectHideFlags: 0\n"
                         "  m_CorrespondingSourceObject: {fileID: 0}\n"
                         "  m_PrefabInstance: {fileID: 0}\n"
                         "  m_PrefabAsset: {fileID: 0}\n"
                         f"  m_GameObject: {{fileID: {go}}}\n"
                         "  m_Enabled: 1\n"
                         "  serializedVersion: 10\n"
                         "  m_Type: 1\n"
                         "  m_Shape: 0\n"
                         "  m_Color: {r: 1, g: 0.95, b: 0.86, a: 1}\n"
                         "  m_Intensity: 1.1\n"
                         "  m_Range: 10\n"
                         "  m_SpotAngle: 30\n"
                         "  m_InnerSpotAngle: 21.80208\n"
                         "  m_Shadows:\n    m_Type: 2\n    m_Resolution: -1\n    m_CustomResolution: -1\n    m_Strength: 1\n    m_Bias: 0.04\n    m_NormalBias: 0.35\n    m_NearPlane: 0.2\n"
                         "  m_Lightmapping: 4\n")
        return doc, cid

    def audiolistener(self, go):
        cid = self.fid()
        doc = (f"--- !u!81 &{cid}\nAudioListener:\n"
               "  m_ObjectHideFlags: 0\n"
               "  m_CorrespondingSourceObject: {fileID: 0}\n"
               "  m_PrefabInstance: {fileID: 0}\n"
               "  m_PrefabAsset: {fileID: 0}\n"
               f"  m_GameObject: {{fileID: {go}}}\n"
               "  m_Enabled: 1\n")
        return doc, cid

    def rigidbody(self, go, mass=1380):
        cid = self.fid()
        doc = (f"--- !u!54 &{cid}\nRigidbody:\n"
               "  m_ObjectHideFlags: 0\n"
               "  m_CorrespondingSourceObject: {fileID: 0}\n"
               "  m_PrefabInstance: {fileID: 0}\n"
               "  m_PrefabAsset: {fileID: 0}\n"
               f"  m_GameObject: {{fileID: {go}}}\n"
               "  serializedVersion: 4\n"
               f"  m_Mass: {mass}\n"
               "  m_Drag: 0.06\n"
               "  m_AngularDrag: 0.22\n"
               "  m_UseGravity: 1\n"
               "  m_IsKinematic: 0\n"
               "  m_Interpolate: 2\n"
               "  m_Constraints: 0\n"
               "  m_CollisionDetection: 2\n")
        return doc, cid

    def boxcollider(self, go, size=(1, 1, 1), center=(0, 0, 0), trigger=False):
        cid = self.fid()
        doc = (f"--- !u!65 &{cid}\nBoxCollider:\n"
               "  m_ObjectHideFlags: 0\n"
               "  m_CorrespondingSourceObject: {fileID: 0}\n"
               "  m_PrefabInstance: {fileID: 0}\n"
               "  m_PrefabAsset: {fileID: 0}\n"
               f"  m_GameObject: {{fileID: {go}}}\n"
               "  m_Material: {fileID: 0}\n"
               "  m_IncludeLayers:\n    serializedVersion: 2\n    m_Bits: 0\n"
               "  m_ExcludeLayers:\n    serializedVersion: 2\n    m_Bits: 0\n"
               f"  m_IsTrigger: {1 if trigger else 0}\n"
               "  m_ProvidesContacts: 0\n"
               "  m_Enabled: 1\n"
               f"  serializedVersion: 3\n  m_Size: {{x: {size[0]}, y: {size[1]}, z: {size[2]}}}\n"
               f"  m_Center: {{x: {center[0]}, y: {center[1]}, z: {center[2]}}}\n")
        return doc, cid

    def wheelcollider(self, go):
        cid = self.fid()
        doc = (f"--- !u!146 &{cid}\nWheelCollider:\n"
                         "  m_ObjectHideFlags: 0\n"
                         "  m_CorrespondingSourceObject: {fileID: 0}\n"
                         "  m_PrefabInstance: {fileID: 0}\n"
                         "  m_PrefabAsset: {fileID: 0}\n"
                         f"  m_GameObject: {{fileID: {go}}}\n"
                         "  m_Material: {fileID: 0}\n"
                         "  m_IncludeLayers:\n    serializedVersion: 2\n    m_Bits: 0\n"
                         "  m_ExcludeLayers:\n    serializedVersion: 2\n    m_Bits: 0\n"
                         "  m_Enabled: 1\n"
                         "  serializedVersion: 3\n"
                         "  m_Center: {x: 0, y: 0, z: 0}\n"
                         "  m_Radius: 0.35\n"
                         "  m_SuspensionDistance: 0.28\n"
                         "  m_SuspensionSpring:\n    spring: 42000\n    damper: 4200\n    targetPosition: 0.5\n"
                         "  m_Mass: 96.6\n"
                         "  m_WheelDampingRate: 0.25\n"
                         "  m_ForwardFriction:\n    m_ExtremumSlip: 0.11\n    m_ExtremumValue: 1\n    m_AsymptoteSlip: 0.48\n    m_AsymptoteValue: 0.82\n    m_Stiffness: 1\n"
                         "  m_SidewaysFriction:\n    m_ExtremumSlip: 0.13\n    m_ExtremumValue: 1\n    m_AsymptoteSlip: 0.42\n    m_AsymptoteValue: 0.72\n    m_Stiffness: 1.18\n"
                         "  m_ForceAppPointDistance: 0.05\n"
                         "  m_EnableEnhancedDeterminism: 0\n")
        return doc, cid

    def build(self, path):
        write(path, self.header() + "\n".join(self.docs))


def generate_scenes():
    S = "Assets/_Project/Scripts/"
    core = S + "Core/"
    world = S + "World/"

    # Boot
    b = SceneBuilder()
    go, tr, _ = b.gameobject("VelocityX_GameLoop")
    d1, c1 = b.mono(go, core + "GameLoop.cs", "  _autoRegisterServices: 1\n  _enableProfiler: 1\n  _maxDelta: 0.1\n")
    b.docs.append(d1)
    b.build("Assets/_Project/Scenes/Boot.unity")

    # MainMenu
    b = SceneBuilder()
    go, _, _ = b.gameobject("VelocityX_GameLoop")
    b.docs.append(b.mono(go, core + "GameLoop.cs", "  _autoRegisterServices: 1\n  _enableProfiler: 1\n")[0])
    go, _, _ = b.gameobject("VelocityX_Camera", tag="MainCamera")
    doc,cid=b.camera(go,(0,4,-12),(8,0,0)); b.docs.append(doc)
    b.docs.append(b.audiolistener(go)[0])
    go, _, _ = b.gameobject("VelocityX_Sun")
    b.docs.append(b.light(go)[0])
    b.docs.append(b.mono(go, world + "DayNightCycle.cs", "  _intensityScale: 1.1\n")[0])
    b.build("Assets/_Project/Scenes/MainMenu.unity")

    # World_Core
    b = SceneBuilder()
    go, _, _ = b.gameobject("VelocityX_GameLoop")
    b.docs.append(b.mono(go, core + "GameLoop.cs", "  _autoRegisterServices: 1\n  _enableProfiler: 1\n")[0])
    go, _, _ = b.gameobject("VelocityX_Camera", tag="MainCamera")
    doc,cid=b.camera(go,(0,4,-10),(0,0,0)); b.docs.append(doc)
    b.docs.append(b.audiolistener(go)[0])
    camrig_doc, camrig_id = b.mono(go, core + "CameraRig.cs",
        "  _chaseOffset: {x: 0, y: 2.35, z: -6.2}\n  _farChaseOffset: {x: 0, y: 3.6, z: -9}\n  _baseFov: 64\n")
    b.docs.append(camrig_doc)
    go, _, _ = b.gameobject("VelocityX_Sun")
    b.docs.append(b.light(go)[0])
    dn_doc, dn_id = b.mono(go, world + "DayNightCycle.cs", "  _intensityScale: 1.1\n")
    b.docs.append(dn_doc)
    go, _, _ = b.gameobject("VelocityX_WorldRuntime")
    b.docs.append(b.mono(go, world + "WorldRuntime.cs",
        f"  _cameraRig: {{fileID: {camrig_id}}}\n  _dayNightCycle: {{fileID: {dn_id}}}\n  _isGaragePreview: 0\n")[0])
    b.build("Assets/_Project/Scenes/World_Core.unity")

    # Additive chunks
    for name, x in (("World_Chunk_01", 80), ("World_Chunk_02", 240)):
        b = SceneBuilder()
        go, tr, _ = b.gameobject("AuthoredChunk_" + name, layer=16, tag="Chunk")
        b.build(f"Assets/_Project/Scenes/{name}.unity")

    # Garage
    b = SceneBuilder()
    go, _, _ = b.gameobject("VelocityX_GameLoop")
    b.docs.append(b.mono(go, core + "GameLoop.cs", "  _autoRegisterServices: 1\n  _enableProfiler: 1\n")[0])
    go, _, _ = b.gameobject("VelocityX_Camera", tag="MainCamera")
    doc,cid=b.camera(go,(6,2.8,-7),(10,-35,0)); b.docs.append(doc)
    b.docs.append(b.audiolistener(go)[0])
    rig_doc, rig_id = b.mono(go, core + "CameraRig.cs", "  _baseFov: 55\n")
    b.docs.append(rig_doc)
    go, _, _ = b.gameobject("VelocityX_Sun")
    b.docs.append(b.light(go)[0])
    b.docs.append(b.mono(go, world + "DayNightCycle.cs", "  _intensityScale: 1.2\n")[0])
    go, _, _ = b.gameobject("VelocityX_GaragePreview")
    b.docs.append(b.mono(go, world + "WorldRuntime.cs",
        f"  _cameraRig: {{fileID: {rig_id}}}\n  _isGaragePreview: 1\n")[0])
    b.build("Assets/_Project/Scenes/Garage.unity")


def generate_prefabs():
    S = "Assets/_Project/Scripts/"

    # Vehicle prefab
    b = SceneBuilder()
    go, tr, _ = b.gameobject("Velocity_GT", layer=10, tag="Vehicle")
    b.docs.append(b.rigidbody(go)[0])
    b.docs.append(b.boxcollider(go, (1.84, 0.92, 4.32), (0, 1.0, 0))[0])
    b.docs.append(b.mono(go, S + "Vehicle/VehicleController.cs",
        "  _wheelColliders:\n" + "".join("  - {fileID: 0}\n" for _ in range(4)) +
        "  _wheelColliderTransforms:\n" + "".join("  - {fileID: 0}\n" for _ in range(4)))[0])
    b.build("Assets/_Project/Prefabs/Vehicles/Velocity_GT.prefab")

    # Detached wheel
    b = SceneBuilder()
    go, tr, _ = b.gameobject("DetachedWheel", layer=14)
    b.docs.append(b.rigidbody(go, 22)[0])
    b.docs.append(b.mono(go, S + "Vehicle/DetachedWheel.cs", "  _lifetime: 14\n")[0])
    b.build("Assets/_Project/Prefabs/DetachedWheels/DetachedWheel.prefab")

    # Checkpoint
    b = SceneBuilder()
    go, tr, _ = b.gameobject("Checkpoint", layer=13, tag="Checkpoint")
    b.docs.append(b.boxcollider(go, (20, 7, 2.5), (0, 3.5, 0), True)[0])
    b.docs.append(b.mono(go, S + "Races/Checkpoint.cs", "  Width: 16\n")[0])
    b.build("Assets/_Project/Prefabs/Checkpoints/Checkpoint.prefab")

    # Traffic
    b = SceneBuilder()
    go, tr, _ = b.gameobject("TrafficVehicle", layer=11, tag="Traffic")
    b.docs.append(b.mono(go, S + "AI/TrafficVehicle.cs")[0])
    b.build("Assets/_Project/Prefabs/Traffic/TrafficVehicle.prefab")

    # FX
    b = SceneBuilder()
    go, tr, _ = b.gameobject("PooledFX", layer=14)
    b.docs.append(b.mono(go, S + "Streaming/PooledFX.cs")[0])
    b.build("Assets/_Project/Prefabs/FX/PooledFX.prefab")
    b = SceneBuilder()
    go, tr, _ = b.gameobject("SkidmarkQuad", layer=14)
    b.docs.append(b.mono(go, S + "Streaming/PooledFX.cs")[0])
    b.build("Assets/_Project/Prefabs/FX/SkidmarkQuad.prefab")

    # Track props
    for name, comp in (("DangerSign", S + "Races/ActivityZone.cs"), ("SpeedTrapGantry", S + "Races/ActivityZone.cs")):
        b = SceneBuilder()
        go, tr, _ = b.gameobject(name, layer=13, tag="Activity")
        b.docs.append(b.boxcollider(go, (20, 8, 20), (0, 4, 0), True)[0])
        b.docs.append(b.mono(go, comp, "  Radius: 12\n")[0])
        b.build(f"Assets/_Project/Prefabs/TrackProps/{name}.prefab")

    # UI root prefab
    b = SceneBuilder()
    go, tr, _ = b.gameobject("VelocityX_UIRoot", layer=5)
    b.docs.append(b.mono(go, S + "UI/UIRoot.cs")[0])
    b.build("Assets/_Project/Prefabs/UI/UIRoot.prefab")


def generate_materials():
    mats = [
        ("CarPaint_Red", "VelocityX/CarPaint", "_BaseColor: {r: 0.78, g: 0.07, b: 0.12, a: 1}\n    _Metallic: 0.62\n    _Smoothness: 0.85\n    _LiveryStyle: 0\n"),
        ("Asphalt", "VelocityX/Road", "_BaseColor: {r: 0.14, g: 0.145, b: 0.155, a: 1}\n    _Wetness: 0\n    _Smoothness: 0.35\n"),
        ("SkidDecal", "VelocityX/SkidDecal", "_BaseColor: {r: 0.03, g: 0.03, b: 0.035, a: 0.72}\n"),
        ("Terrain_Vertex", "VelocityX/SimpleLitInstanced", "_BaseColor: {r: 1, g: 1, b: 1, a: 1}\n    _Metallic: 0\n    _Smoothness: 0.15\n"),
    ]
    for name, shader, props in mats:
        sg = guid("Assets/_Project/Shaders/" + shader.split("/")[-1] + ".shader")
        write(f"Assets/_Project/Materials/{name}.mat",
              "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n"
              "--- !u!21 &2100000\nMaterial:\n"
              "  serializedVersion: 8\n"
              "  m_ObjectHideFlags: 0\n"
              f"  m_Name: {name}\n"
              "  m_Shader: {fileID: 4800000, guid: " + sg + ", type: 3}\n"
              "  m_ShaderKeywords: \n"
              "  m_LightmapFlags: 4\n"
              "  m_EnableInstancingVariants: 1\n"
              "  m_DoubleSidedGI: 0\n"
              "  m_CustomRenderQueue: -1\n"
              "  stringTagMap: {}\n"
              "  disabledShaderPasses: []\n"
              "  m_SavedProperties:\n"
              "    serializedVersion: 3\n"
              "    m_TexEnvs: []\n"
              f"    m_Floats:\n{props}"
              "    m_Colors: []\n")


def generate_build_settings():
    scenes = ["Boot", "MainMenu", "World_Core", "World_Chunk_01", "World_Chunk_02", "Garage"]
    lines = ["%YAML 1.1", "%TAG !u! tag:unity3d.com,2011:", "--- !u!1045 &1", "EditorBuildSettings:",
             "  m_ObjectHideFlags: 0", "  serializedVersion: 2", "  m_Scenes:"]
    for s in scenes:
        rel = f"Assets/_Project/Scenes/{s}.unity"
        lines.append(f"  - enabled: 1\n    path: {rel}\n    guid: {guid(rel)}")
    lines.append("  m_configObjects: {}")
    write("ProjectSettings/EditorBuildSettings.asset", "\n".join(lines) + "\n")


def main():
    generate_textures()
    generate_scenes()
    generate_prefabs()
    generate_materials()
    generate_build_settings()
    generate_metas()
    print("VELOCITY X deterministic assets generated successfully.")


if __name__ == "__main__":
    main()

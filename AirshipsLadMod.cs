/*
AirshipsLadMod mod by Ladsm
Mod for Airships 2 from Landfall Archives
Adds: more things to land on, floor insted of endless pit, zoomer,
disables screen shake, speed indecator and pos reseter.

mit license:
Copyright (c) 2026 Ladsm

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
*/

using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirshipsLadMod
{
    [BepInPlugin("com.modder.airships2.LadMod", "Airships2LadMod", "1.0.0")]
    public class LadModPlugin : BaseUnityPlugin
    {
        private Vector3? startingRigPos;
        private Quaternion? startingRigRot;
        private float? defaultFov;
        private float? defaultOrthoSize;

        private AssetBundle islandBundle;
        private GameObject islandPrefab;
        private Texture2D gridTex;
        private Material gridMat;
        private readonly List<Material> spawnedMaterials = new List<Material>();

        [Header("Zoom Settings")]
        public float minFov = 10f;
        public float maxFov = 110f;
        public float keyZoomSpeed = 100f;
        public float zoomSmoothness = 12f;
        public float minOrthoSize = 5f;
        public float maxOrthoSize = 250f;
        private float targetFov;
        private float targetOrthoSize;
        private bool zoomInitialized = false;

        [Header("Speed UI Settings")]
        public bool showSpeedUi = true;
        public float speedSmoothing = 10f;

        private Vector3 lastRigPos;
        private bool hasLastPos = false;
        private float currentSpeedKmh = 0f;

        private void Awake()
        {
            string bundlePath = Path.Combine(Paths.PluginPath, "custom_islands");
            islandBundle = AssetBundle.LoadFromFile(bundlePath);

            if (islandBundle != null)
            {
                islandPrefab = islandBundle.LoadAsset<GameObject>("Island");
                Logger.LogInfo("Loaded custom_islands AssetBundle!");
            }
            else
            {
                Logger.LogError("Failed to load custom_islands AssetBundle!");
            }

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            CleanupSceneMaterials();

            if (gridMat != null) Destroy(gridMat);
            if (gridTex != null) Destroy(gridTex);
            if (islandBundle != null) islandBundle.Unload(false);
        }

        private void CleanupSceneMaterials()
        {
            for (int i = 0; i < spawnedMaterials.Count; i++)
            {
                if (spawnedMaterials[i] != null)
                {
                    Destroy(spawnedMaterials[i]);
                }
            }
            spawnedMaterials.Clear();
        }

        private void ResetSpeedTracking()
        {
            hasLastPos = false;
            currentSpeedKmh = 0f;
        }

        private void DisableScreenShake()
        {
            int disabledCount = 0;

            foreach (UnityEngine.Object obj in UnityEngine.Object.FindObjectsOfType(typeof(RotationShake)))
            {
                if (obj is RotationShake rotShake)
                {
                    rotShake.multiplier = 0f;
                    rotShake.enabled = false;
                    disabledCount++;
                }
            }

            foreach (UnityEngine.Object obj in UnityEngine.Object.FindObjectsOfType(typeof(ScaleShake)))
            {
                if (obj is ScaleShake scaleShake)
                {
                    scaleShake.multiplier = 0f;
                    scaleShake.enabled = false;
                    disabledCount++;
                }
            }

            if (disabledCount > 0)
            {
                Logger.LogInfo($"Disabled {disabledCount} shake component(s).");
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Logger.LogInfo($"Scene loaded: {scene.name} (index {scene.buildIndex})");
            CleanupSceneMaterials();
            startingRigPos = null;
            startingRigRot = null;
            defaultFov = null;
            defaultOrthoSize = null;
            zoomInitialized = false;
            ResetSpeedTracking();
            DisableScreenShake();
            if (Camera.main != null)
            {
                Transform rig = Camera.main.transform.root;
                startingRigPos = rig.position;
                startingRigRot = rig.rotation;
                Logger.LogInfo($"Saved starting rig ({rig.name}) position: {startingRigPos.Value}");

                CaptureDefaultZoom(Camera.main);
            }

            if (islandPrefab != null && scene.name == "Procedural")
            {
                if (gridMat == null)
                {
                    gridMat = CreateGridTileMaterial(
                        new Color(0.6902f, 0.6980f, 0.4353f),
                        new Color(0.7529f, 0.7529f, 0.4784f),
                        resolution: 64,
                        borderThickness: 2
                    );
                }

                GameObject safetyFloor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                safetyFloor.name = "SafetyCatchFloor";
                safetyFloor.transform.position = new Vector3(0f, -300f, 0f);
                safetyFloor.transform.localScale = new Vector3(20000f, 5f, 20000f);
                ApplyGridMaterial(safetyFloor, gridMat, 0.02f);

                Vector3 startOrigin = new Vector3(0f, -42.29f, -143.09f);
                const int islandCount = 750;

                for (int i = 0; i < islandCount; i++)
                {
                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    float distance = Random.Range(250f, 1750f);

                    float spawnX = startOrigin.x + Mathf.Cos(angle) * distance;
                    float spawnZ = startOrigin.z + Mathf.Sin(angle) * distance;
                    float spawnY = startOrigin.y + Random.Range(-25f, 25f);

                    Vector3 spawnPos = new Vector3(spawnX, spawnY, spawnZ);
                    Quaternion randomRot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                    GameObject island = Instantiate(islandPrefab, spawnPos, randomRot);
                    float scaleMultiplier = Random.Range(0.7f, 1.8f);
                    island.transform.localScale *= scaleMultiplier;

                    ApplyGridMaterial(island, gridMat, 0.2f);
                }
            }
        }

        private void CaptureDefaultZoom(Camera cam)
        {
            if (cam == null) return;

            if (cam.orthographic)
            {
                if (!defaultOrthoSize.HasValue)
                    defaultOrthoSize = cam.orthographicSize;

                targetOrthoSize = Mathf.Clamp(defaultOrthoSize.Value, minOrthoSize, maxOrthoSize);
            }
            else
            {
                if (!defaultFov.HasValue)
                    defaultFov = cam.fieldOfView;

                targetFov = Mathf.Clamp(defaultFov.Value, minFov, maxFov);
            }

            zoomInitialized = true;
        }

        private void ResetZoom(Camera cam)
        {
            if (cam == null) return;

            if (cam.orthographic && defaultOrthoSize.HasValue)
            {
                targetOrthoSize = Mathf.Clamp(defaultOrthoSize.Value, minOrthoSize, maxOrthoSize);
                cam.orthographicSize = targetOrthoSize;
            }
            else if (!cam.orthographic && defaultFov.HasValue)
            {
                targetFov = Mathf.Clamp(defaultFov.Value, minFov, maxFov);
                cam.fieldOfView = targetFov;
            }
        }

        private void HandleZoom(Camera cam)
        {
            if (cam == null) return;
            if (!zoomInitialized) CaptureDefaultZoom(cam);

            bool isCtrlHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            float keyDelta = 0f;

            if (isCtrlHeld)
            {
                if (Input.GetKey(KeyCode.Equals) || Input.GetKey(KeyCode.KeypadPlus))
                    keyDelta += keyZoomSpeed * Time.unscaledDeltaTime;

                if (Input.GetKey(KeyCode.Minus) || Input.GetKey(KeyCode.KeypadMinus))
                    keyDelta -= keyZoomSpeed * Time.unscaledDeltaTime;
            }

            float lerpFactor = 1f - Mathf.Exp(-zoomSmoothness * Time.unscaledDeltaTime);

            if (cam.orthographic)
            {
                if (Mathf.Abs(keyDelta) > 0.0001f)
                    targetOrthoSize -= keyDelta * 2f;

                targetOrthoSize = Mathf.Clamp(targetOrthoSize, minOrthoSize, maxOrthoSize);
                cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetOrthoSize, lerpFactor);
            }
            else
            {
                if (Mathf.Abs(keyDelta) > 0.0001f)
                    targetFov -= keyDelta;

                targetFov = Mathf.Clamp(targetFov, minFov, maxFov);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, lerpFactor);
            }
        }

        private void UpdateSpeed(Transform rig)
        {
            if (rig == null || Time.deltaTime <= 0.0001f) return;

            Vector3 currentPos = rig.position;
            if (!hasLastPos)
            {
                lastRigPos = currentPos;
                hasLastPos = true;
                currentSpeedKmh = 0f;
                return;
            }
            float speedMetersPerSec = Vector3.Distance(currentPos, lastRigPos) / Time.deltaTime;
            float instantSpeedKmh = speedMetersPerSec * 3.6f;

            float lerpFactor = 1f - Mathf.Exp(-speedSmoothing * Time.deltaTime);
            currentSpeedKmh = Mathf.Lerp(currentSpeedKmh, instantSpeedKmh, lerpFactor);
            lastRigPos = currentPos;
        }

        private Material CreateGridTileMaterial(Color fillColor, Color lineColor, int resolution = 64, int borderThickness = 2)
        {
            if (gridTex != null) Destroy(gridTex);

            gridTex = new Texture2D(resolution, resolution, TextureFormat.RGBA32, true)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat
            };

            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    bool isBorder = x < borderThickness || x >= resolution - borderThickness ||
                                    y < borderThickness || y >= resolution - borderThickness;
                    gridTex.SetPixel(x, y, isBorder ? lineColor : fillColor);
                }
            }

            gridTex.Apply();

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);

            if (mat.HasProperty("_BaseMap"))
                mat.SetTexture("_BaseMap", gridTex);
            else
                mat.mainTexture = gridTex;
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", 0f);
            if (mat.HasProperty("_Glossiness"))
                mat.SetFloat("_Glossiness", 0f);
            return mat;
        }

        private void ApplyGridMaterial(GameObject target, Material baseMat, float tileScaleMultiplier = 1f)
        {
            foreach (MeshRenderer renderer in target.GetComponentsInChildren<MeshRenderer>())
            {
                Material instanceMat = new Material(baseMat);
                spawnedMaterials.Add(instanceMat);
                Vector3 size = renderer.bounds.size;
                Vector2 tiling = new Vector2(size.x * tileScaleMultiplier, size.z * tileScaleMultiplier);
                if (instanceMat.HasProperty("_BaseMap"))
                    instanceMat.SetTextureScale("_BaseMap", tiling);
                else
                    instanceMat.mainTextureScale = tiling;
                renderer.material = instanceMat;
            }
        }

        private void Update()
        {
            if (Camera.main != null)
            {
                HandleZoom(Camera.main);
                UpdateSpeed(Camera.main.transform.root);
            }

            if (Input.GetKeyDown(KeyCode.F9) && Camera.main != null)
            {
                Transform rig = Camera.main.transform.root;
                Vector3 camPos = Camera.main.transform.position;
                Vector3 rigPos = rig.position;
                Logger.LogInfo($"Camera Pos: X={camPos.x:F2}, Y={camPos.y:F2}, Z={camPos.z:F2} | Rig ({rig.name}) Pos: X={rigPos.x:F2}, Y={rigPos.y:F2}, Z={rigPos.z:F2}");
                Logger.LogInfo($"Current time: {Time.realtimeSinceStartup:F2}s");
                const float eyeHeightOffset = 1.70f;
                const float tolerance = 0.35f;
                if (System.Math.Abs(camPos.x - rigPos.x) > tolerance ||
                System.Math.Abs((camPos.y - eyeHeightOffset) - rigPos.y) > tolerance ||
                System.Math.Abs(camPos.z - rigPos.z) > tolerance)
                {
                    Logger.LogInfo("Mismatch!");
                }
            }

            if (Input.GetKeyDown(KeyCode.F10) && Camera.main != null && startingRigPos.HasValue)
            {
                Transform rig = Camera.main.transform.root;
                CharacterController cc = rig.GetComponentInChildren<CharacterController>();
                if (cc != null) cc.enabled = false;
                rig.position = startingRigPos.Value;
                if (startingRigRot.HasValue) rig.rotation = startingRigRot.Value;
                Rigidbody rb = rig.GetComponentInChildren<Rigidbody>();
                if (rb != null)
                {
                    rb.velocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                if (cc != null) cc.enabled = true;
                ResetZoom(Camera.main);
                ResetSpeedTracking();
            }
        }

        private void OnGUI()
        {
            if (!showSpeedUi || Camera.main == null) return;

            const float x = 16f;
            const float y = 16f;
            const float width = 170f;
            const float height = 34f;

            GUI.Box(new Rect(x, y, width, height), GUIContent.none);

            GUIStyle labelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };

            GUI.Label(new Rect(x, y, width, height), $"Speed: {currentSpeedKmh:F1} km/h", labelStyle);
        }
    }
}
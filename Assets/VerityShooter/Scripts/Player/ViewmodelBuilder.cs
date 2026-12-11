using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using VerityShooter.Combat;
using VerityShooter.Utils;

namespace VerityShooter.Player
{
    /// <summary>
    /// Builds first-person weapon viewmodels from real FBX models loaded from Resources/Models/Weapons.
    /// Falls back to procedural primitives if a model is missing.
    /// </summary>
    public static class ViewmodelBuilder
    {
        private static readonly Dictionary<int, string> _weaponModelPaths = new Dictionary<int, string>
        {
            { 0, "Models/Weapons/Pistol_1" },
            { 1, "Models/Weapons/SubmachineGun_1" },
            { 2, "Models/Weapons/Shotgun_1" },
            { 3, "Models/Weapons/AssaultRifle_1" },
            { 4, "Models/Weapons/SniperRifle_1" },
            { 5, "Models/Weapons/Bullpup_1" },
            { 6, null }, // Plasma cannon - no model in pack, keep procedural
            { 7, "Models/Weapons/Shotgun_ShortStock" },
            { 8, "Models/Weapons/AssaultRifle2_1" },
            { 9, "Models/Weapons/Pistol_6" },
        };

        private static readonly Dictionary<int, Material> _slotMaterials = new Dictionary<int, Material>();

        public static GameObject Build(WeaponDefinition definition, Transform camera, out Transform muzzle)
        {
            GameObject holder = new GameObject("Viewmodel_" + definition.slot);
            holder.transform.SetParent(camera, false);

            Vector3 basePos = BasePosition(definition.slot);
            Quaternion baseRot = BaseRotation(definition.slot);
            holder.transform.localPosition = basePos;
            holder.transform.localRotation = baseRot;
            holder.transform.localScale = Vector3.one * (0.75f * definition.viewmodelScale);

            // Use procedural viewmodels — they render correctly at runtime with URP.
            // FBX assets remain in Resources/Models/Weapons for editor-side setup.
            GameObject model = BuildProcedural(holder.transform, definition);

            if (model != null)
            {
                // Keep the rotation/scale/position set in LoadWeaponModel — don't reset them!
                model.transform.SetParent(holder.transform, false);
            }

            muzzle = FindMuzzle(holder.transform, definition.slot);
            if (muzzle == null)
            {
                GameObject muzzleGo = new GameObject("Muzzle");
                muzzleGo.transform.SetParent(holder.transform, false);
                muzzleGo.transform.localPosition = MuzzlePosition(definition.slot);
                muzzle = muzzleGo.transform;
            }

            return holder;
        }

        private static GameObject LoadWeaponModel(string resourcePath, WeaponDefinition definition)
        {
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                Debug.LogWarning("[ViewmodelBuilder] Weapon model NOT FOUND: " + resourcePath);
                return null;
            }
            Debug.Log("[ViewmodelBuilder] Loaded weapon model: " + resourcePath + " name=" + prefab.name);

            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            instance.name = "Weapon_" + definition.slot;

            // Remove colliders/rigidbodies from the viewmodel
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(collider);
            foreach (Rigidbody body in instance.GetComponentsInChildren<Rigidbody>(true))
                UnityEngine.Object.DestroyImmediate(body);

            // Convert materials to URP and tint to weapon color
            if (MaterialFactory.SrpActive) ConvertMaterialsToUrp(instance, definition);

            // FBX weapons are already in real-world scale (~1.8m pistol).
            // Use a modest scale for first-person view so it looks natural.
            // FBX guns are modeled pointing along +X (length on X axis, thin on Z).
            // Rotate -90° around Y so the barrel points forward (+Z, camera direction).
            instance.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

            // Use the LARGEST dimension (gun length after rotation) to normalize size
            Bounds bounds = CalculateBounds(instance);
            float maxDim = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (maxDim > 0.01f)
            {
                // Target gun length ~0.6 world units (holder applies 0.75x on top)
                float scale = 0.6f / maxDim;
                scale = Mathf.Clamp(scale, 0.01f, 5f);
                instance.transform.localScale = Vector3.one * scale;
                instance.transform.localPosition = new Vector3(0f, -bounds.center.y * scale, -bounds.center.z * scale);
            }

            return instance;
        }

        private static void ConvertMaterialsToUrp(GameObject root, WeaponDefinition definition)
        {
            Dictionary<string, Material> converted = new Dictionary<string, Material>();
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < materials.Length; m++)
                {
                    Material source = materials[m];
                    string key = source != null ? source.name : ("null_" + i + "_" + m);

                    Material target;
                    if (!converted.TryGetValue(key, out target))
                    {
                        target = new Material(MaterialFactory.LitShader) { name = "VerityGun_" + key };
                        if (source != null && source.shader != null && !source.shader.name.StartsWith("Universal"))
                        {
                            Texture texture = source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : null;
                            if (target.HasProperty("_BaseMap")) target.SetTexture("_BaseMap", texture);
                            if (target.HasProperty("_MainTex")) target.SetTexture("_MainTex", texture);
                        }
                        // Use a bright metal look so the gun is always visible
                        Color bodyColor = definition != null ? definition.bodyColor : new Color(0.3f, 0.32f, 0.36f);
                        MaterialFactory.SetColor(target, Color.Lerp(bodyColor, Color.white, 0.3f));
                        if (target.HasProperty("_Smoothness")) target.SetFloat("_Smoothness", 0.3f);
                        if (target.HasProperty("_Metallic")) target.SetFloat("_Metallic", 0.25f);
                        converted[key] = target;
                    }
                    materials[m] = target;
                    changed = true;
                }
                if (changed) renderer.sharedMaterials = materials;
            }
        }

        private static Transform FindMuzzle(Transform root, int slot)
        {
            // Search for a muzzle/barrel transform by name
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                string name = child.name.ToLowerInvariant();
                if (name.Contains("muzzle") || name.Contains("barrel_end") || name.Contains("barrel_tip"))
                    return child;
            }

            // Fallback: use the last child at the front of the weapon
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            if (children.Length > 1)
            {
                // Return the child furthest along +Z (front of weapon)
                Transform furthest = null;
                float maxZ = float.MinValue;
                foreach (Transform child in children)
                {
                    if (child == root) continue;
                    if (child.localPosition.z > maxZ)
                    {
                        maxZ = child.localPosition.z;
                        furthest = child;
                    }
                }
                if (furthest != null) return furthest;
            }

            return null;
        }

        private static GameObject BuildProcedural(Transform root, WeaponDefinition definition)
        {
            // Fallback to procedural if FBX missing
            Material metal = MaterialFactory.Lit("gun_metal", new Color(0.17f, 0.18f, 0.20f), 0.7f, 0.4f);
            Material body = MaterialFactory.Lit("gun_body_" + definition.slot, definition.bodyColor, 0.45f, 0.18f);
            Material accent = MaterialFactory.Lit("gun_accent_" + definition.slot,
                Color.Lerp(definition.bodyColor, new Color(1f, 0.85f, 0.3f), 0.5f), 0.5f, 0.12f);
            Material dark = MaterialFactory.Lit("gun_dark", new Color(0.06f, 0.07f, 0.08f), 0.4f, 0.25f);
            Material glass = MaterialFactory.Lit("gun_glass", new Color(0.3f, 0.6f, 1f, 0.5f), 0.2f, 0f);

            switch (definition.slot)
            {
                case 0: BuildPistol(root, metal, body, accent, dark); break;
                case 1: BuildSMG(root, metal, metal, body, accent, dark); break;
                case 2: BuildShotgun(root, metal, body, accent, dark); break;
                case 3: BuildRifle(root, metal, body, accent, dark); break;
                case 4: BuildSniper(root, metal, metal, body, accent, dark, glass); break;
                case 5: BuildMinigun(root, metal, body, accent, dark); break;
                case 6: BuildPlasmaCannon(root, metal, body, accent, dark, glass); break;
                case 7: BuildHeavyShotgun(root, metal, body, accent, dark); break;
                case 8: BuildLMG(root, metal, metal, body, accent, dark); break;
                case 9: BuildEnergyPistol(root, metal, body, accent, dark, glass); break;
            }
            return null;
        }

        // ------------------------------------------------------------------ base pose per slot

        private static Vector3 BasePosition(int slot)
        {
            switch (slot)
            {
                case 0: return new Vector3(0.35f, -0.28f, 0.65f);
                case 1: return new Vector3(0.30f, -0.30f, 0.60f);
                case 2: return new Vector3(0.38f, -0.32f, 0.55f);
                case 3: return new Vector3(0.32f, -0.26f, 0.72f);
                case 4: return new Vector3(0.25f, -0.24f, 0.85f);
                case 5: return new Vector3(0.40f, -0.34f, 0.55f);
                case 6: return new Vector3(0.35f, -0.30f, 0.65f);
                case 7: return new Vector3(0.39f, -0.34f, 0.55f);
                case 8: return new Vector3(0.36f, -0.36f, 0.60f);
                case 9: return new Vector3(0.31f, -0.26f, 0.68f);
                default: return new Vector3(0.30f, -0.26f, 0.65f);
            }
        }

        private static Quaternion BaseRotation(int slot)
        {
            switch (slot)
            {
                case 0: return Quaternion.Euler(3f, -2f, 2f);
                case 1: return Quaternion.Euler(4f, -3f, 1f);
                case 2: return Quaternion.Euler(5f, -4f, 0f);
                case 3: return Quaternion.Euler(2f, -2f, 1f);
                case 4: return Quaternion.Euler(1f, -1f, 0f);
                case 5: return Quaternion.Euler(6f, -5f, 2f);
                case 6: return Quaternion.Euler(3f, -2f, 1f);
                case 7: return Quaternion.Euler(5f, -4f, 0f);
                case 8: return Quaternion.Euler(4f, -3f, 1f);
                case 9: return Quaternion.Euler(2f, -2f, 2f);
                default: return Quaternion.Euler(3f, -2f, 0f);
            }
        }

        private static Vector3 MuzzlePosition(int slot)
        {
            switch (slot)
            {
                case 0: return new Vector3(0f, 0.02f, 0.42f);
                case 1: return new Vector3(0f, 0.02f, 0.55f);
                case 2: return new Vector3(0f, 0f, 0.62f);
                case 3: return new Vector3(0f, 0.01f, 0.72f);
                case 4: return new Vector3(0f, 0.01f, 0.95f);
                case 5: return new Vector3(0f, 0f, 0.78f);
                case 6: return new Vector3(0f, 0.02f, 0.58f);
                case 7: return new Vector3(0f, 0f, 0.65f);
                case 8: return new Vector3(0f, 0f, 0.72f);
                case 9: return new Vector3(0f, 0.02f, 0.50f);
                default: return new Vector3(0f, 0f, 0.55f);
            }
        }

        // ------------------------------------------------------------------ procedural fallbacks

        private static void Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale,
            Quaternion rotation, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.Destroy(collider);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.transform.localRotation = rotation;
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static void Cylinder(Transform parent, string name, Vector3 position, float radius, float height,
            Quaternion rotation, Material material)
        {
            Part(parent, name, PrimitiveType.Cylinder, position,
                new Vector3(radius * 2f, height * 0.5f, radius * 2f), rotation, material);
        }

        private static void BuildPistol(Transform root, Material metal, Material body, Material accent, Material dark)
        {
            Part(root, "Slide", PrimitiveType.Cube, new Vector3(0f, 0.05f, 0.18f),
                new Vector3(0.13f, 0.08f, 0.42f), Quaternion.identity, body);
            Cylinder(root, "Barrel", new Vector3(0f, 0.05f, 0.46f), 0.028f, 0.34f, Quaternion.Euler(90f, 0f, 0f), metal);
            Part(root, "Frame", PrimitiveType.Cube, new Vector3(0f, -0.02f, 0.08f),
                new Vector3(0.14f, 0.12f, 0.26f), Quaternion.identity, body);
            Part(root, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.18f, -0.04f),
                new Vector3(0.11f, 0.24f, 0.13f), Quaternion.Euler(12f, 0f, 0f), dark);
            Part(root, "Magazine", PrimitiveType.Cube, new Vector3(0f, -0.18f, 0.06f),
                new Vector3(0.085f, 0.16f, 0.11f), Quaternion.Euler(-6f, 0f, 0f), metal);
            Part(root, "FrontSight", PrimitiveType.Cube, new Vector3(0f, 0.11f, 0.44f),
                new Vector3(0.02f, 0.025f, 0.02f), Quaternion.identity, accent);
            Part(root, "RearSight", PrimitiveType.Cube, new Vector3(0f, 0.11f, 0.26f),
                new Vector3(0.02f, 0.025f, 0.03f), Quaternion.identity, accent);
            Part(root, "Serrations", PrimitiveType.Cube, new Vector3(0.078f, 0.05f, 0.30f),
                new Vector3(0.01f, 0.03f, 0.24f), Quaternion.identity, accent);
        }

        private static void BuildSMG(Transform root, Material metal, Material metalDark, Material body, Material accent, Material dark)
        {
            Part(root, "Receiver", PrimitiveType.Cube, new Vector3(0f, 0f, 0.12f),
                new Vector3(0.15f, 0.13f, 0.52f), Quaternion.identity, body);
            Cylinder(root, "Barrel", new Vector3(0f, 0f, 0.48f), 0.03f, 0.48f, Quaternion.Euler(90f, 0f, 0f), metal);
            Part(root, "Stock", PrimitiveType.Cube, new Vector3(0f, -0.03f, -0.32f),
                new Vector3(0.13f, 0.14f, 0.24f), Quaternion.Euler(6f, 0f, 0f), dark);
            Part(root, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.16f, -0.04f),
                new Vector3(0.12f, 0.22f, 0.13f), Quaternion.Euler(14f, 0f, 0f), dark);
            Part(root, "Magazine", PrimitiveType.Cube, new Vector3(0f, -0.16f, 0.08f),
                new Vector3(0.095f, 0.18f, 0.12f), Quaternion.Euler(-8f, 0f, 0f), metal);
            Part(root, "TopRail", PrimitiveType.Cube, new Vector3(0f, 0.09f, 0.30f),
                new Vector3(0.04f, 0.012f, 0.42f), Quaternion.identity, metal);
            Part(root, "Sight", PrimitiveType.Cube, new Vector3(0f, 0.105f, 0.44f),
                new Vector3(0.03f, 0.03f, 0.04f), Quaternion.identity, accent);
        }

        private static void BuildShotgun(Transform root, Material metal, Material body, Material accent, Material dark)
        {
            Part(root, "Receiver", PrimitiveType.Cube, new Vector3(0f, 0f, 0.14f),
                new Vector3(0.17f, 0.15f, 0.48f), Quaternion.identity, body);
            Cylinder(root, "BarrelL", new Vector3(-0.045f, 0f, 0.52f), 0.04f, 0.62f, Quaternion.Euler(90f, 0f, 0f), metal);
            Cylinder(root, "BarrelR", new Vector3(0.045f, 0f, 0.52f), 0.04f, 0.62f, Quaternion.Euler(90f, 0f, 0f), metal);
            Part(root, "Stock", PrimitiveType.Cube, new Vector3(0f, -0.04f, -0.34f),
                new Vector3(0.15f, 0.16f, 0.26f), Quaternion.Euler(8f, 0f, 0f), dark);
            Part(root, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.18f, -0.04f),
                new Vector3(0.13f, 0.24f, 0.14f), Quaternion.Euler(16f, 0f, 0f), dark);
            Part(root, "Pump", PrimitiveType.Cube, new Vector3(0f, -0.04f, 0.40f),
                new Vector3(0.16f, 0.10f, 0.28f), Quaternion.identity, body);
            Part(root, "Sight", PrimitiveType.Cube, new Vector3(0f, 0.115f, 0.44f),
                new Vector3(0.035f, 0.035f, 0.04f), Quaternion.identity, accent);
        }

        private static void BuildRifle(Transform root, Material metal, Material body, Material accent, Material dark)
        {
            Part(root, "Receiver", PrimitiveType.Cube, new Vector3(0f, 0f, 0.16f),
                new Vector3(0.15f, 0.13f, 0.56f), Quaternion.identity, body);
            Cylinder(root, "Barrel", new Vector3(0f, 0f, 0.60f), 0.026f, 0.68f, Quaternion.Euler(90f, 0f, 0f), metal);
            Part(root, "Stock", PrimitiveType.Cube, new Vector3(0f, -0.03f, -0.40f),
                new Vector3(0.12f, 0.15f, 0.30f), Quaternion.Euler(4f, 0f, 0f), body);
            Part(root, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.16f, -0.05f),
                new Vector3(0.11f, 0.20f, 0.12f), Quaternion.Euler(14f, 0f, 0f), dark);
            Part(root, "Magazine", PrimitiveType.Cube, new Vector3(0f, -0.16f, 0.09f),
                new Vector3(0.09f, 0.17f, 0.11f), Quaternion.Euler(-8f, 0f, 0f), metal);
            Part(root, "TopRail", PrimitiveType.Cube, new Vector3(0f, 0.09f, 0.34f),
                new Vector3(0.04f, 0.012f, 0.48f), Quaternion.identity, metal);
            Part(root, "Sight", PrimitiveType.Cube, new Vector3(0f, 0.105f, 0.50f),
                new Vector3(0.03f, 0.03f, 0.04f), Quaternion.identity, accent);
        }

        private static void BuildSniper(Transform root, Material metal, Material metalDark, Material body, Material accent, Material dark, Material glass)
        {
            Part(root, "Receiver", PrimitiveType.Cube, new Vector3(0f, 0f, 0.20f),
                new Vector3(0.14f, 0.12f, 0.62f), Quaternion.identity, body);
            Cylinder(root, "Barrel", new Vector3(0f, 0f, 0.72f), 0.024f, 0.95f, Quaternion.Euler(90f, 0f, 0f), metal);
            Part(root, "Stock", PrimitiveType.Cube, new Vector3(0f, -0.03f, -0.46f),
                new Vector3(0.11f, 0.14f, 0.36f), Quaternion.Euler(2f, 0f, 0f), body);
            Part(root, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.16f, -0.05f),
                new Vector3(0.10f, 0.18f, 0.11f), Quaternion.Euler(14f, 0f, 0f), dark);
            Part(root, "Magazine", PrimitiveType.Cube, new Vector3(0f, -0.16f, 0.10f),
                new Vector3(0.08f, 0.12f, 0.10f), Quaternion.Euler(-6f, 0f, 0f), metal);
            Cylinder(root, "Scope", new Vector3(0f, 0.16f, 0.24f), 0.05f, 0.20f, Quaternion.Euler(90f, 0f, 0f), dark);
            Part(root, "ScopeLens", PrimitiveType.Cube, new Vector3(0f, 0.16f, 0.36f),
                new Vector3(0.05f, 0.05f, 0.02f), Quaternion.identity, glass);
            Part(root, "ScopeMount", PrimitiveType.Cube, new Vector3(0f, 0.09f, 0.28f),
                new Vector3(0.06f, 0.02f, 0.08f), Quaternion.identity, metalDark);
            Part(root, "BipodL", PrimitiveType.Cube, new Vector3(-0.06f, -0.04f, 0.52f),
                new Vector3(0.015f, 0.08f, 0.04f), Quaternion.Euler(0f, 0f, 8f), metalDark);
            Part(root, "BipodR", PrimitiveType.Cube, new Vector3(0.06f, -0.04f, 0.52f),
                new Vector3(0.015f, 0.08f, 0.04f), Quaternion.Euler(0f, 0f, -8f), metalDark);
        }

        private static void BuildMinigun(Transform root, Material metal, Material body, Material accent, Material dark)
        {
            Part(root, "Body", PrimitiveType.Cube, new Vector3(0f, 0f, 0.10f),
                new Vector3(0.18f, 0.17f, 0.50f), Quaternion.identity, body);
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI * 2f / 6f;
                float x = Mathf.Cos(angle) * 0.065f;
                float z = Mathf.Sin(angle) * 0.065f;
                Cylinder(root, "Barrel_" + i, new Vector3(x, 0f, 0.58f + z), 0.024f, 0.65f, Quaternion.Euler(90f, 0f, 0f), metal);
            }
            Part(root, "Drum", PrimitiveType.Cylinder, new Vector3(0f, -0.12f, 0.10f),
                new Vector3(0.20f, 0.12f, 0.20f), Quaternion.identity, body);
            Part(root, "Stock", PrimitiveType.Cube, new Vector3(0f, -0.04f, -0.30f),
                new Vector3(0.16f, 0.16f, 0.24f), Quaternion.Euler(6f, 0f, 0f), dark);
            Part(root, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.20f, -0.04f),
                new Vector3(0.14f, 0.26f, 0.15f), Quaternion.Euler(18f, 0f, 0f), dark);
            Part(root, "Belt", PrimitiveType.Cube, new Vector3(0.12f, -0.04f, 0.05f),
                new Vector3(0.05f, 0.06f, 0.30f), Quaternion.Euler(0f, 0f, 12f), accent);
        }

        private static void BuildPlasmaCannon(Transform root, Material metal, Material body, Material accent, Material dark, Material glass)
        {
            Part(root, "Housing", PrimitiveType.Cube, new Vector3(0f, 0f, 0.12f),
                new Vector3(0.16f, 0.15f, 0.50f), Quaternion.identity, body);
            Cylinder(root, "Emitter", new Vector3(0f, 0f, 0.50f), 0.035f, 0.52f, Quaternion.Euler(90f, 0f, 0f), metal);
            Part(root, "Core", PrimitiveType.Sphere, new Vector3(0f, 0f, 0.32f),
                new Vector3(0.08f, 0.08f, 0.08f), Quaternion.identity, accent);
            Part(root, "CoreGlow", PrimitiveType.Sphere, new Vector3(0f, 0f, 0.32f),
                new Vector3(0.06f, 0.06f, 0.06f), Quaternion.identity, glass);
            Part(root, "CoilL", PrimitiveType.Cube, new Vector3(-0.10f, -0.02f, 0.20f),
                new Vector3(0.03f, 0.08f, 0.12f), Quaternion.Euler(0f, 0f, 10f), dark);
            Part(root, "CoilR", PrimitiveType.Cube, new Vector3(0.10f, -0.02f, 0.20f),
                new Vector3(0.03f, 0.08f, 0.12f), Quaternion.Euler(0f, 0f, -10f), dark);
            Part(root, "Stock", PrimitiveType.Cube, new Vector3(0f, -0.03f, -0.32f),
                new Vector3(0.13f, 0.14f, 0.26f), Quaternion.Euler(6f, 0f, 0f), dark);
            Part(root, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.18f, -0.04f),
                new Vector3(0.11f, 0.22f, 0.13f), Quaternion.Euler(16f, 0f, 0f), dark);
        }

        private static void BuildHeavyShotgun(Transform root, Material metal, Material body, Material accent, Material dark)
        {
            Part(root, "Receiver", PrimitiveType.Cube, new Vector3(0f, 0f, 0.12f),
                new Vector3(0.20f, 0.18f, 0.44f), Quaternion.identity, body);
            Cylinder(root, "BarrelL", new Vector3(-0.055f, 0f, 0.46f), 0.05f, 0.60f, Quaternion.Euler(90f, 0f, 0f), metal);
            Cylinder(root, "BarrelR", new Vector3(0.055f, 0f, 0.46f), 0.05f, 0.60f, Quaternion.Euler(90f, 0f, 0f), metal);
            Part(root, "Stock", PrimitiveType.Cube, new Vector3(0f, -0.05f, -0.30f),
                new Vector3(0.18f, 0.19f, 0.30f), Quaternion.Euler(10f, 0f, 0f), dark);
            Part(root, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.20f, -0.02f),
                new Vector3(0.15f, 0.26f, 0.15f), Quaternion.Euler(18f, 0f, 0f), dark);
            Part(root, "Pump", PrimitiveType.Cube, new Vector3(0f, -0.04f, 0.34f),
                new Vector3(0.19f, 0.12f, 0.30f), Quaternion.identity, body);
            Part(root, "Sight", PrimitiveType.Cube, new Vector3(0f, 0.13f, 0.42f),
                new Vector3(0.04f, 0.04f, 0.05f), Quaternion.identity, accent);
        }

        private static void BuildLMG(Transform root, Material metal, Material metalDark, Material body, Material accent, Material dark)
        {
            Part(root, "Receiver", PrimitiveType.Cube, new Vector3(0f, 0f, 0.14f),
                new Vector3(0.17f, 0.15f, 0.58f), Quaternion.identity, body);
            Cylinder(root, "Barrel", new Vector3(0f, 0f, 0.62f), 0.028f, 0.85f, Quaternion.Euler(90f, 0f, 0f), metal);
            Cylinder(root, "Shroud", new Vector3(0f, 0f, 0.72f), 0.045f, 0.75f, Quaternion.Euler(90f, 0f, 0f), metalDark);
            Part(root, "Stock", PrimitiveType.Cube, new Vector3(0f, -0.04f, -0.36f),
                new Vector3(0.14f, 0.16f, 0.28f), Quaternion.Euler(6f, 0f, 0f), dark);
            Part(root, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.18f, -0.04f),
                new Vector3(0.12f, 0.23f, 0.13f), Quaternion.Euler(16f, 0f, 0f), dark);
            Part(root, "BoxMag", PrimitiveType.Cube, new Vector3(0f, 0.14f, 0.18f),
                new Vector3(0.10f, 0.09f, 0.40f), Quaternion.identity, metal);
            Part(root, "BipodL", PrimitiveType.Cube, new Vector3(-0.07f, -0.04f, 0.50f),
                new Vector3(0.015f, 0.09f, 0.05f), Quaternion.Euler(0f, 0f, 10f), metalDark);
            Part(root, "BipodR", PrimitiveType.Cube, new Vector3(0.07f, -0.04f, 0.50f),
                new Vector3(0.015f, 0.09f, 0.05f), Quaternion.Euler(0f, 0f, -10f), metalDark);
        }

        private static void BuildEnergyPistol(Transform root, Material metal, Material body, Material accent, Material dark, Material glass)
        {
            Part(root, "Frame", PrimitiveType.Cube, new Vector3(0f, 0f, 0.10f),
                new Vector3(0.12f, 0.10f, 0.38f), Quaternion.identity, body);
            Cylinder(root, "Emitter", new Vector3(0f, 0f, 0.36f), 0.03f, 0.30f, Quaternion.Euler(90f, 0f, 0f), metal);
            Part(root, "Cell", PrimitiveType.Cube, new Vector3(0f, -0.10f, 0.10f),
                new Vector3(0.08f, 0.12f, 0.12f), Quaternion.identity, accent);
            Part(root, "CellGlow", PrimitiveType.Cube, new Vector3(0f, -0.10f, 0.10f),
                new Vector3(0.06f, 0.10f, 0.10f), Quaternion.identity, glass);
            Part(root, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.20f, -0.02f),
                new Vector3(0.09f, 0.20f, 0.11f), Quaternion.Euler(14f, 0f, 0f), dark);
            Part(root, "FinL", PrimitiveType.Cube, new Vector3(-0.07f, 0.02f, 0.22f),
                new Vector3(0.02f, 0.06f, 0.14f), Quaternion.Euler(0f, 0f, 12f), metal);
            Part(root, "FinR", PrimitiveType.Cube, new Vector3(0.07f, 0.02f, 0.22f),
                new Vector3(0.02f, 0.06f, 0.14f), Quaternion.Euler(0f, 0f, -12f), metal);
        }

        private static Bounds CalculateBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }
    }
}
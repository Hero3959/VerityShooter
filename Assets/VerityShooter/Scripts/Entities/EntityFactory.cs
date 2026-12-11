using UnityEngine;
using UnityEngine.Rendering;
using VerityShooter.Utils;

namespace VerityShooter.Entities
{
    /// <summary>Builds the grinning bouncing ball visuals used by every Verity variant.</summary>
    public static class EntityFactory
    {
        private static Mesh _sphere;
        private static Mesh _faceCap;
        private static Mesh _horn;
        private static PhysicsMaterial _physics;

        public static Mesh Sphere
        {
            get
            {
                if (_sphere == null)
                {
                    _sphere = MeshFactory.CreateUVSphere(1f, 24, 16);
                    _sphere.name = "VerityBodySphere";
                }
                return _sphere;
            }
        }

        public static Mesh FaceCap
        {
            get
            {
                if (_faceCap == null)
                {
                    _faceCap = MeshFactory.CreateFaceCap(1f, 66f, 28, 10);
                    _faceCap.name = "VerityFace";
                }
                return _faceCap;
            }
        }

        private static Mesh HornMesh
        {
            get
            {
                if (_horn == null)
                {
                    _horn = MeshFactory.CreateCone(0.22f, 0.62f, 7, true);
                    _horn.name = "VerityHorn";
                }
                return _horn;
            }
        }

        public static VerityEntity Create(EntityDefinition definition, EntitySpawner spawner, Transform parent)
        {
            GameObject root = new GameObject("Verity_" + definition.kind + (definition.mini ? "_Mini" : ""));
            root.transform.SetParent(parent, false);

            Rigidbody body = root.AddComponent<Rigidbody>();
            body.mass = Mathf.Max(0.35f, 1.1f * definition.radius);
            body.linearDamping = 0.05f;
            body.angularDamping = 0.6f;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.None;
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.sleepThreshold = 0.02f;

            SphereCollider collider = root.AddComponent<SphereCollider>();
            collider.radius = definition.radius;
            collider.center = Vector3.zero;
            collider.sharedMaterial = BallPhysicsMaterial;

            Transform visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            GameObject bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(visual, false);
            bool heavy = definition.kind == EntityKind.Heavy;
            bool elite = definition.elite;
            float bodySize = heavy ? Mathf.Max(1.2f, definition.radius * 2.2f) : (elite ? definition.radius * 2.6f : definition.radius);
            bodyGo.transform.localScale = Vector3.one * bodySize;
            MeshFilter bodyFilter = bodyGo.AddComponent<MeshFilter>();
            bodyFilter.sharedMesh = Sphere;
            MeshRenderer bodyRenderer = bodyGo.AddComponent<MeshRenderer>();
            bodyRenderer.sharedMaterial = BodyMaterial(definition, heavy, elite);
            bodyRenderer.shadowCastingMode = ShadowCastingMode.On;
            bodyRenderer.receiveShadows = true;

            GameObject faceGo = new GameObject("Face");
            faceGo.transform.SetParent(visual, false);
            faceGo.transform.localScale = Vector3.one * (bodySize * 0.98f);
            faceGo.transform.localPosition = new Vector3(0f, 0f, bodySize * 0.06f);
            MeshFilter faceFilter = faceGo.AddComponent<MeshFilter>();
            faceFilter.sharedMesh = FaceCap;
            MeshRenderer faceRenderer = faceGo.AddComponent<MeshRenderer>();
            Texture2D faceTexture = TextureFactory.FaceTexture(heavy ? new Color(0.55f, 0.5f, 0.45f) : (elite ? new Color(1f, 0.8f, 0.2f) : definition.color));
            faceRenderer.sharedMaterial = MaterialFactory.TexturedLit("face_" + definition.kind, faceTexture, Color.white, 0.18f);
            faceRenderer.shadowCastingMode = ShadowCastingMode.Off;
            faceRenderer.receiveShadows = false;

            if (heavy)
            {
                GameObject armor = new GameObject("Armor");
                armor.transform.SetParent(visual, false);
                float r = definition.radius;
                AddPlate(armor.transform, "PlateL", new Vector3(-r * 0.55f, r * 0.35f, 0f), new Vector3(r * 0.42f, r * 0.9f, r * 0.9f));
                AddPlate(armor.transform, "PlateR", new Vector3(r * 0.55f, r * 0.35f, 0f), new Vector3(r * 0.42f, r * 0.9f, r * 0.9f));
            }

            if (elite)
            {
                AddHorn(visual, new Vector3(-0.6f, 1.0f, 0f), new Vector3(0f, 0f, 24f), definition, new Color(1f, 0.75f, 0.2f));
                AddHorn(visual, new Vector3(0.6f, 1.0f, 0f), new Vector3(0f, 0f, -24f), definition, new Color(1f, 0.75f, 0.2f));
            }

            if (definition.kind == EntityKind.Red || definition.kind == EntityKind.Orange)
            {
                AddHorn(visual, new Vector3(-0.48f, 0.74f, 0.05f), new Vector3(0f, 0f, 22f), definition, new Color(0.93f, 0.9f, 0.82f));
                AddHorn(visual, new Vector3(0.48f, 0.74f, 0.05f), new Vector3(0f, 0f, -22f), definition, new Color(0.93f, 0.9f, 0.82f));
            }
            if (definition.kind == EntityKind.Purple)
            {
                GameObject aura = new GameObject("Aura");
                aura.transform.SetParent(visual, false);
                aura.transform.localPosition = new Vector3(0f, -definition.radius * 0.95f, 0f);
                aura.transform.localScale = new Vector3(definition.radius * 1.5f, 1f, definition.radius * 1.5f);
                MeshFilter auraFilter = aura.AddComponent<MeshFilter>();
                auraFilter.sharedMesh = MeshFactory.CreateRing(0.55f, 1f, 32);
                MeshRenderer auraRenderer = aura.AddComponent<MeshRenderer>();
                auraRenderer.sharedMaterial = MaterialFactory.UniqueTransparent(new Color(0.65f, 0.3f, 1f, 0.38f));
                auraRenderer.shadowCastingMode = ShadowCastingMode.Off;
                auraRenderer.receiveShadows = false;
            }

            VerityEntity entity = root.AddComponent<VerityEntity>();
            entity.Configure(definition, spawner, body, collider, visual, bodyRenderer, faceRenderer);
            root.SetActive(false);
            return entity;
        }

        private static void AddPlate(Transform parent, string name, Vector3 position, Vector3 scale)
        {
            GameObject plate = new GameObject(name);
            plate.transform.SetParent(parent, false);
            plate.transform.localPosition = position;
            plate.transform.localScale = scale;
            MeshFilter filter = plate.AddComponent<MeshFilter>();
            filter.sharedMesh = new Mesh();
            MeshRenderer renderer = plate.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFactory.Lit("heavy_armor", new Color(0.32f, 0.3f, 0.28f), 0.4f, 0.6f);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void AddHorn(Transform parent, Vector3 localPosition, Vector3 euler, EntityDefinition definition, Color color)
        {
            GameObject horn = new GameObject("Horn");
            horn.transform.SetParent(parent, false);
            horn.transform.localPosition = localPosition * definition.radius;
            horn.transform.localRotation = Quaternion.Euler(euler);
            horn.transform.localScale = Vector3.one * definition.radius;
            MeshFilter filter = horn.AddComponent<MeshFilter>();
            filter.sharedMesh = HornMesh;
            MeshRenderer renderer = horn.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialFactory.Lit("horn_" + definition.kind, color, 0.2f);
            renderer.shadowCastingMode = ShadowCastingMode.On;
        }

        private static Material BodyMaterial(EntityDefinition definition, bool heavy = false, bool elite = false)
        {
            Color color = heavy ? new Color(0.58f, 0.55f, 0.5f) : (elite ? new Color(1f, 0.78f, 0.2f) : definition.color);
            Material material = MaterialFactory.Lit("entity_" + definition.kind, color, 0.3f);
            if (!heavy && (definition.kind == EntityKind.Blue || definition.kind == EntityKind.Purple || definition.kind == EntityKind.Orange || elite))
            {
                MaterialFactory.SetEmission(material, color, 0.45f);
            }
            return material;
        }

        private static PhysicsMaterial BallPhysicsMaterial
        {
            get
            {
                if (_physics == null)
                {
                    _physics = new PhysicsMaterial("VerityBall")
                    {
                        bounciness = 0.12f,
                        dynamicFriction = 0.55f,
                        staticFriction = 0.55f,
                        bounceCombine = PhysicsMaterialCombine.Average,
                        frictionCombine = PhysicsMaterialCombine.Average
                    };
                }
                return _physics;
            }
        }
    }
}

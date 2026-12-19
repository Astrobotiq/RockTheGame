using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace New_Scripts.GhostScreens
{
    /// <summary>
    /// Ekran hayaletinin geride bıraktığı sönen pozlar: o anki açık renderer'ların kopyası, aynı materyallerle. Parlama,
    /// iç tel konumu ve taç rengi poz anındaki değerle <see cref="MaterialPropertyBlock"/>'tan verilir. Bütün pozlar
    /// baştan kurulur; oynatma sırasında yeni nesne yaratılmaz.
    /// </summary>
    internal sealed class GhostScreenTrail
    {
        // Panonun (Background 100) üstünde, canlı hayaletin (200'den başlar) altında.
        private const int LowestOrder = 101;
        private const int HighestOrder = 199;
        private const float NewestAlpha = 0.75f;
        private const int MaxLinePoints = 128;

        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int WireOriginId = Shader.PropertyToID("_WireOrigin");
        private static readonly int ExhaustedId = Shader.PropertyToID("_Exhausted");

        private sealed class Pose
        {
            public GameObject Root;
            public SortingGroup Group;
            public Renderer[] Parts;
            public float[] Alphas;
            public float Time;
        }

        private readonly Renderer[] _sources;
        private readonly GameObject _root;
        private readonly Pose[] _poses;
        private readonly SortingGroup[] _groups;
        private readonly Vector3[] _points = new Vector3[MaxLinePoints];
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private int _newest = -1;

        public IReadOnlyList<SortingGroup> Groups => _groups;

        public int Visible
        {
            get
            {
                int count = 0;
                foreach (var pose in _poses)
                    if (pose.Root.activeSelf) count++;
                return count;
            }
        }

        public GhostScreenTrail(GameObject ghost, int poseCount, Scene scene)
        {
            _sources = ghost.GetComponentsInChildren<Renderer>(true);
            _root = new GameObject("[Screen Ghost Trail]") { hideFlags = GhostScreen.TemporaryFlags };
            SceneManager.MoveGameObjectToScene(_root, scene);

            _poses = new Pose[poseCount];
            _groups = new SortingGroup[poseCount];
            for (int i = 0; i < poseCount; i++) _poses[i] = CreatePose(i);
        }

        private Pose CreatePose(int index)
        {
            var pose = new Pose
            {
                Root = new GameObject("Pose"),
                Parts = new Renderer[_sources.Length],
                Alphas = new float[_sources.Length]
            };
            pose.Root.transform.SetParent(_root.transform, false);
            pose.Group = _groups[index] = pose.Root.AddComponent<SortingGroup>();
            pose.Group.sortingLayerName = "Background";

            for (int i = 0; i < _sources.Length; i++)
            {
                Renderer source = _sources[i];
                var go = new GameObject(source.name);
                go.transform.SetParent(pose.Root.transform, false);
                Renderer part;
                if (source is LineRenderer sourceLine)
                {
                    var line = go.AddComponent<LineRenderer>();
                    line.useWorldSpace = sourceLine.useWorldSpace;
                    line.alignment = sourceLine.alignment;
                    line.textureMode = sourceLine.textureMode;
                    line.numCapVertices = sourceLine.numCapVertices;
                    line.numCornerVertices = sourceLine.numCornerVertices;
                    part = line;
                }
                else
                {
                    part = go.AddComponent<SpriteRenderer>();
                }
                part.sharedMaterial = source.sharedMaterial;
                part.sortingLayerID = source.sortingLayerID;
                part.sortingOrder = source.sortingOrder;
                part.renderingLayerMask = source.renderingLayerMask;
                pose.Parts[i] = part;
            }
            pose.Root.SetActive(false);
            return pose;
        }

        /// <summary>Hayaletin şu anki görüntüsünü bir poza kopyalar (en eski pozun yerine).</summary>
        public void Capture(float time)
        {
            _newest = (_newest + 1) % _poses.Length;
            Pose pose = _poses[_newest];
            pose.Time = time;
            for (int i = 0; i < _sources.Length; i++) Copy(_sources[i], pose, i);
            pose.Root.SetActive(true);

            // Yeni poz üstte.
            for (int k = 0; k < _poses.Length; k++)
                _poses[(_newest - k + _poses.Length) % _poses.Length].Group.sortingOrder = Mathf.Max(LowestOrder, HighestOrder - k);
        }

        private void Copy(Renderer source, Pose pose, int index)
        {
            Renderer part = pose.Parts[index];
            part.enabled = source.enabled && source.gameObject.activeInHierarchy;
            if (!part.enabled) return;

            Transform from = source.transform;
            part.transform.SetPositionAndRotation(from.position, from.rotation);
            part.transform.localScale = from.lossyScale;

            if (source is SpriteRenderer sprite)
            {
                var copy = (SpriteRenderer)part;
                copy.sprite = sprite.sprite;
                copy.flipX = sprite.flipX;
                copy.flipY = sprite.flipY;
                pose.Alphas[index] = sprite.color.a;
            }
            else
            {
                var line = (LineRenderer)source;
                var copy = (LineRenderer)part;
                int count = line.GetPositions(_points);
                copy.positionCount = count;
                copy.SetPositions(_points); // fazlası yok sayılır
                copy.widthMultiplier = line.widthMultiplier;
                copy.widthCurve = line.widthCurve;
                pose.Alphas[index] = line.startColor.a;
            }

            Material material = source.sharedMaterial;
            _block.Clear();
            _block.SetFloat(FlashId, material.GetFloat(FlashId));
            _block.SetFloat(BlendId, material.GetFloat(BlendId));
            _block.SetFloat(ExhaustedId, material.GetFloat(ExhaustedId));
            _block.SetVector(WireOriginId, material.GetVector(WireOriginId));
            part.SetPropertyBlock(_block);
        }

        /// <summary>Pozları yaşa göre söndürür; süresi dolan kapanır.</summary>
        public void Fade(float time, float fade)
        {
            foreach (var pose in _poses)
            {
                if (!pose.Root.activeSelf) continue;
                float alpha = NewestAlpha * (1f - (time - pose.Time) / fade);
                if (alpha <= 0f)
                {
                    pose.Root.SetActive(false);
                    continue;
                }
                for (int i = 0; i < pose.Parts.Length; i++)
                {
                    var color = new Color(1f, 1f, 1f, alpha * pose.Alphas[i]); // tel shader'ı yalnız alfayı okur
                    if (pose.Parts[i] is SpriteRenderer sprite) sprite.color = color;
                    else if (pose.Parts[i] is LineRenderer line) line.startColor = line.endColor = color;
                }
            }
        }

        public void Clear()
        {
            foreach (var pose in _poses)
                if (pose.Root != null) pose.Root.SetActive(false);
        }

        public void Destroy()
        {
            if (_root == null) return;
            if (Application.isPlaying) Object.Destroy(_root);
            else Object.DestroyImmediate(_root);
        }
    }
}

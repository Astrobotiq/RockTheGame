using System.Collections.Generic;
using UnityEngine;

namespace New_Scripts.Death
{
    /// <summary>
    /// Alt yollardan şerit mesh kurar. Shader şekli bilmez, yalnız şunları okur:
    /// UV0 = (s, n), UV1 = (L, kapalı mı), UV2 = orta çizginin yerel teğeti. Duvar şeklinde köşegen
    /// birleşimlerinde s, <see cref="PathSample.Slide"/> ile köşe başına kaydırılır.
    /// </summary>
    public static class SpikePathMeshBuilder
    {
        public static void Build(Mesh mesh, IReadOnlyList<SubPath> paths, float extentOut, float extentIn)
        {
            var vertices = new List<Vector3>();
            var pathCoords = new List<Vector2>();
            var pathInfo = new List<Vector2>();
            var tangents = new List<Vector2>();
            var triangles = new List<int>();

            foreach (var path in paths)
            {
                var info = new Vector2(path.Length, path.Closed ? 1f : 0f);
                for (int i = 0; i < path.Samples.Count; i++)
                {
                    PathSample sample = path.Samples[i];
                    if (i > 0)
                    {
                        int a = vertices.Count - 2;
                        triangles.AddRange(new[] { a, a + 2, a + 1, a + 2, a + 3, a + 1 });
                    }

                    vertices.Add(sample.Position + sample.Normal * extentOut);
                    vertices.Add(sample.Position - sample.Normal * extentIn);
                    pathCoords.Add(new Vector2(sample.S + sample.Slide * extentOut, extentOut));
                    pathCoords.Add(new Vector2(sample.S - sample.Slide * extentIn, -extentIn));
                    pathInfo.Add(info);
                    pathInfo.Add(info);
                    tangents.Add(sample.Tangent);
                    tangents.Add(sample.Tangent);
                }
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, pathCoords);
            mesh.SetUVs(1, pathInfo);
            mesh.SetUVs(2, tangents);
            mesh.SetTriangles(triangles, 0);
        }
    }
}

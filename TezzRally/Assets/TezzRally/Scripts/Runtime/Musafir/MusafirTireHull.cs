using System.Collections.Generic;
using UnityEngine;

namespace TezzRally
{
    internal static class MusafirTireHull
    {
        internal static Mesh Create()
        {
            // Four rings form a closed, bevelled tire. X is the non-spinning axle.
            const int sides = 24;
            var vertices = new List<Vector3>(4 * sides);
            var triangles = new List<int>((8 * sides - 4) * 3);
            for (int ring = 0; ring < 4; ring++)
            {
                float axial = ring switch { 0 => -.5f, 1 => -.36f, 2 => .36f, _ => .5f };
                float radial = ring is 0 or 3 ? .91f : 1.013f;
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * (2 * Mathf.PI / sides);
                    vertices.Add(new Vector3(axial, radial * Mathf.Cos(angle), radial * Mathf.Sin(angle)));
                    if (ring < 3)
                    {
                        int a = ring * sides + i;
                        int b = ring * sides + (i + 1) % sides;
                        triangles.Add(a);
                        triangles.Add(b);
                        triangles.Add(b + sides);
                        triangles.Add(a);
                        triangles.Add(b + sides);
                        triangles.Add(a + sides);
                    }
                }
            }

            int end = 3 * sides;
            for (int i = 1; i < sides - 1; i++)
            {
                triangles.Add(0);
                triangles.Add(i + 1);
                triangles.Add(i);
                triangles.Add(end);
                triangles.Add(end + i);
                triangles.Add(end + i + 1);
            }

            var mesh = new Mesh { name = "Musafir Tire Contact Hull" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }
    }
}

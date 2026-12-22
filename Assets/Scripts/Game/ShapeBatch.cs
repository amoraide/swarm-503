using UnityEngine;
using UnityEngine.Rendering;

namespace Swarm.Game
{
    /// <summary>
    /// Collects flat polygons and draws them all as one mesh, so the whole swarm costs a single
    /// draw call. Buffers are allocated once. Shapes that do not fit are skipped.
    /// </summary>
    public sealed class ShapeBatch
    {
        private const int MaxVertices = 24000;
        private const int MaxIndices = 72000;

        private readonly Vector3[] vertices = new Vector3[MaxVertices];
        private readonly Color32[] colors = new Color32[MaxVertices];
        private readonly ushort[] indices = new ushort[MaxIndices];
        private int vertexCount;
        private int indexCount;

        public ShapeBatch()
        {
            Mesh = new Mesh { name = "Shapes", indexFormat = IndexFormat.UInt16 };
            Mesh.MarkDynamic();
        }

        public Mesh Mesh { get; }

        /// <summary>Starts a new frame.</summary>
        public void Begin()
        {
            vertexCount = 0;
            indexCount = 0;
        }

        /// <summary>Adds a regular polygon with one corner pointing along <paramref name="angle"/> (radians).</summary>
        public void AddPolygon(Vector2 centre, float radius, int sides, float angle, Color32 color)
        {
            if (!HasRoom(sides))
            {
                return;
            }

            int first = vertexCount;
            for (int i = 0; i < sides; i++)
            {
                float corner = angle + (i * 2f * Mathf.PI / sides);
                AddVertex(centre.x + (Mathf.Cos(corner) * radius), centre.y + (Mathf.Sin(corner) * radius), color);
            }

            AddTriangles(first, sides);
        }

        /// <summary>Adds an upright rectangle.</summary>
        public void AddRectangle(Vector2 centre, float halfWidth, float halfHeight, Color32 color)
        {
            if (!HasRoom(4))
            {
                return;
            }

            int first = vertexCount;
            AddVertex(centre.x - halfWidth, centre.y - halfHeight, color);
            AddVertex(centre.x - halfWidth, centre.y + halfHeight, color);
            AddVertex(centre.x + halfWidth, centre.y + halfHeight, color);
            AddVertex(centre.x + halfWidth, centre.y - halfHeight, color);
            AddTriangles(first, 4);
        }

        /// <summary>Adds a straight line.</summary>
        public void AddLine(Vector2 from, Vector2 to, float halfWidth, Color32 color)
        {
            if (!HasRoom(4))
            {
                return;
            }

            Vector2 side = Vector2.Perpendicular((to - from).normalized) * halfWidth;
            int first = vertexCount;
            AddVertex(from.x - side.x, from.y - side.y, color);
            AddVertex(from.x + side.x, from.y + side.y, color);
            AddVertex(to.x + side.x, to.y + side.y, color);
            AddVertex(to.x - side.x, to.y - side.y, color);
            AddTriangles(first, 4);
        }

        /// <summary>Uploads the frame to the mesh.</summary>
        public void End()
        {
            Mesh.Clear();
            Mesh.SetVertices(vertices, 0, vertexCount);
            Mesh.SetColors(colors, 0, vertexCount);
            Mesh.SetIndices(indices, 0, indexCount, MeshTopology.Triangles, 0, calculateBounds: false);

            // Shapes off screen are already skipped, so never let Unity hide the whole mesh.
            Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
        }

        private bool HasRoom(int sides) =>
            vertexCount + sides <= MaxVertices && indexCount + ((sides - 2) * 3) <= MaxIndices;

        private void AddVertex(float x, float y, Color32 color)
        {
            vertices[vertexCount] = new Vector3(x, y, 0f);
            colors[vertexCount] = color;
            vertexCount++;
        }

        private void AddTriangles(int first, int sides)
        {
            for (int i = 1; i < sides - 1; i++)
            {
                indices[indexCount++] = (ushort)first;
                indices[indexCount++] = (ushort)(first + i);
                indices[indexCount++] = (ushort)(first + i + 1);
            }
        }
    }
}

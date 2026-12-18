using System.Collections.Generic;
using UnityEngine;

public class ARPlanePlacementValidator : MonoBehaviour
{
    //Create a triangle used to check if the position is inside a detected surface
    private struct Triangle
    {
        public Vector3 a, b, c;

        public Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            this.a = a;
            this.b = b;
            this.c = c;
        }
    }

    [Header("Placement Settings")]
    [SerializeField] private float surfaceOffset = 0.03f;
    [SerializeField] private int placementAttempts = 300;

    private readonly List<Triangle> horizontalTriangles = new List<Triangle>();

    //Get the horizontal surfaces from the frozen planes
    public void SetFrozenPlanes(Transform frozenRoot)
    {
        //Clear the previous triangle data
        horizontalTriangles.Clear();
        //To check if forzen plane exits
        if (frozenRoot == null)
            return;
        //Find the mesh filter of the plane
        MeshFilter[] filters =
            frozenRoot.GetComponentsInChildren<MeshFilter>();

        foreach (MeshFilter filter in filters)
        {
             //Check if the object is a horizontal plane and if the object have a mesh
            if (filter.sharedMesh == null ||
                !filter.gameObject.name.Contains("Horizontal"))
                continue;
            //Then extract the mesh data
            Mesh mesh = filter.sharedMesh;

            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            //This converts each triangle into world coordinate as it is needed to compare them to the actual platform placement position
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = filter.transform.TransformPoint(
                    vertices[triangles[i]]);

                Vector3 b = filter.transform.TransformPoint(
                    vertices[triangles[i + 1]]);

                Vector3 c = filter.transform.TransformPoint(
                    vertices[triangles[i + 2]]);
                //Check the orientation of triangle
                Vector3 normal = Vector3.Cross(
                    b - a,
                    c - a
                ).normalized;
                //Check how closely the triangle face upwards and reject triangle that are too steep
                if (Vector3.Dot(normal, Vector3.up) < 0.9f)
                    continue;
                //Store the horizontal triangle that can be used
                horizontalTriangles.Add(new Triangle(a, b, c));
            }
        }
    }

    //Find a random position where a platform can be placed
    public bool TryFindPlacement(
        Vector2 footprint,
        Quaternion rotation,
        List<Vector3> occupiedPositions,
        float minimumSpacing,
        out Vector3 position)
    {
        position = Vector3.zero;
        //No valid placement
        if (horizontalTriangles.Count == 0)
            return false;

        for (int i = 0; i < placementAttempts; i++)
        {
            //Choose random triangle and generate a random point in triangle
            Triangle triangle = horizontalTriangles[
                Random.Range(0, horizontalTriangles.Count)];

            float r1 = Mathf.Sqrt(Random.value);
            float r2 = Random.value;

            Vector3 candidate =
                (1 - r1) * triangle.a +
                (r1 * (1 - r2)) * triangle.b +
                (r1 * r2) * triangle.c;
            //Rize the point slightly
            candidate += Vector3.up * surfaceOffset;
            //Check if platform fit and if it is too close to another platform
            if (!IsFootprintValid(candidate, rotation, footprint))
                continue;

            if (IsTooClose(candidate, occupiedPositions, minimumSpacing))
                continue;

            position = candidate;
            return true;
        }

        return false;
    }

    //Check whether a platform is too close to another platform
    private bool IsTooClose(
        Vector3 position,
        List<Vector3> occupiedPositions,
        float minimumSpacing)
    {
        foreach (Vector3 occupied in occupiedPositions)
        {
            Vector3 difference = position - occupied;
            difference.y = 0;

            if (difference.magnitude < minimumSpacing)
                return true;
        }

        return false;
    }

    //Check whether all four platform corners are on a frozen plane
    public bool IsFootprintValid(
        Vector3 center,
        Quaternion rotation,
        Vector2 footprint)
    {
        float halfWidth = footprint.x * 0.5f;
        float halfDepth = footprint.y * 0.5f;

        Vector3[] corners =
        {
            new Vector3(-halfWidth, 0, -halfDepth),
            new Vector3(-halfWidth, 0, halfDepth),
            new Vector3(halfWidth, 0, -halfDepth),
            new Vector3(halfWidth, 0, halfDepth)
        };

        foreach (Vector3 corner in corners)
        {
            Vector3 worldCorner = center + rotation * corner;

            if (!IsPointOnFrozenPlane(worldCorner))
                return false;
        }

        return true;
    }

    //Check whether a point belongs to any frozen plane triangle
    private bool IsPointOnFrozenPlane(Vector3 point)
    {
        foreach (Triangle triangle in horizontalTriangles)
        {
            if (PointInTriangleXZ(
                point,
                triangle.a,
                triangle.b,
                triangle.c))
            {
                return true;
            }
        }

        return false;
    }

    //Check whether a point is inside a triangle
    private bool PointInTriangleXZ(
        Vector3 point,
        Vector3 a,
        Vector3 b,
        Vector3 c)
    {
        Vector2 p = new Vector2(point.x, point.z);

        Vector2 v0 = new Vector2(c.x - a.x, c.z - a.z);
        Vector2 v1 = new Vector2(b.x - a.x, b.z - a.z);
        Vector2 v2 = new Vector2(p.x - a.x, p.y - a.z);

        float dot00 = Vector2.Dot(v0, v0);
        float dot01 = Vector2.Dot(v0, v1);
        float dot02 = Vector2.Dot(v0, v2);
        float dot11 = Vector2.Dot(v1, v1);
        float dot12 = Vector2.Dot(v1, v2);

        float denominator = dot00 * dot11 - dot01 * dot01;

        if (Mathf.Abs(denominator) < 0.00001f)
            return false;

        float u = (dot11 * dot02 - dot01 * dot12) / denominator;
        float v = (dot00 * dot12 - dot01 * dot02) / denominator;

        return u >= -0.001f &&
               v >= -0.001f &&
               u + v <= 1.001f;
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Loosely following this tutorial from Sasquatch B Studios
// https://youtu.be/TbGEKpdsmCI?si=wAsl6Sgzy5cBGFtr

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(EdgeCollider2D))]
[RequireComponent(typeof(WaterTriggerHandler))]

public class Water : MonoBehaviour
{

    [Header("Spring")]
    [SerializeField] private float springConstant = 1.4f;
    [SerializeField] private float damping = 1.1f;
    [SerializeField] private float spread = 6.5f;
    [SerializeField, Range(1, 10)] private int waveIterations = 8;
    [SerializeField, Range(0f, 20f)] private float speedMultiplier = 5.5f;


    [Header("Force")]
    public float forceMultiplier = 0.2f;
    [Range(1f, 50f)] public float maxForce = 5f;

    [Header("Collision")]
    [SerializeField, Range(1f, 10f)] private float playerCollisionRadiusMult = 4.15f;


    [Header("Water Mesh")]

    // How many horizontal vertices make up the top and bottom rows of the water mesh (basically, the resolution)
    [Range(2, 500)] public int numXVertices = 70;
    // Width of the water
    public float width = 10f;
    // Height of the water
    public float height = 4f;

    public Material WaterMaterial;

    // The water should only have a top row and bottom row of vertices
    private const int NUM_Y_VERTICES = 2;

    [Header("Gizmo")]
    public Color GizmoColor = Color.white;

    private Mesh mesh;
    private MeshRenderer meshRenderer;
    private MeshFilter meshFilter;

    private Vector3[] vertices;
    private int[] topVerticesIndex;

    private EdgeCollider2D coll;

    private class WaterPoint
    {
        public float velocity, acceleration, pos, targetHeight;
    }

    private List<WaterPoint> waterPoints = new List<WaterPoint>();

    private void Start()
    {
        coll = GetComponent<EdgeCollider2D>();

        GenerateMesh();
        CreateWaterPoints();
    }

    private void Reset()
    {
        coll = GetComponent<EdgeCollider2D>();
        coll.isTrigger = true;
    }

    private void FixedUpdate()
    {
        // Update all of the spring positions except for the top left and top right vertices
        for (int i = 1; i < waterPoints.Count - 1; i++)
        {
            WaterPoint point = waterPoints[i];

            float x = point.pos - point.targetHeight;
            float acceleration = -springConstant * x - damping * point.velocity;
            point.pos += point.velocity * speedMultiplier * Time.fixedDeltaTime;

            vertices[topVerticesIndex[i]].y = point.pos;
            point.velocity += acceleration * speedMultiplier * Time.fixedDeltaTime;
        }

        // Waves
        for (int j = 0; j < waveIterations; j++)
        {
            for (int i = 1; i < waterPoints.Count - 1; i++)
            {
                float leftDelta = spread * (waterPoints[i].pos - waterPoints[i - 1].pos) * speedMultiplier * Time.fixedDeltaTime;
                waterPoints[i - 1].velocity += leftDelta;

                float rightDelta = spread * (waterPoints[i].pos - waterPoints[i + 1].pos) * speedMultiplier * Time.fixedDeltaTime;
                waterPoints[i + 1].velocity += rightDelta;
            }
        }

        // Update the mesh
        mesh.vertices = vertices;
        mesh.RecalculateBounds();
    }

    public void Splash(Collider2D collision, float force)
    {
        float centerX = collision.bounds.center.x;
        float halfWidth = Mathf.Max(collision.bounds.extents.x * playerCollisionRadiusMult, 0.5f);

        for (int i = 0; i < waterPoints.Count; i++)
        {
            float vertexWorldX = transform.TransformPoint(vertices[topVerticesIndex[i]]).x;

            if (Mathf.Abs(vertexWorldX - centerX) <= halfWidth)
            {
                // Falloff so the center vertex gets full force and outer vertices get less
                waterPoints[i].velocity = force;
            }
        }
    }

    public void ResetEdgeCollider()
    {
        coll = GetComponent<EdgeCollider2D>();

        Vector2[] newPoints = new Vector2[2];

        Vector2 firstPoint = new Vector2(vertices[topVerticesIndex[0]].x, vertices[topVerticesIndex[0]].y);
        newPoints[0] = firstPoint;

        Vector2 secondPoint = new Vector2(vertices[topVerticesIndex[topVerticesIndex.Length - 1]].x, vertices[topVerticesIndex[topVerticesIndex.Length - 1]].y);
        newPoints[1] = secondPoint;

        coll.offset = Vector2.zero;
        coll.points = newPoints;
    }

    public void GenerateMesh()
    {
        mesh = new Mesh();

        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        // Add the vertices
        vertices = new Vector3[numXVertices * NUM_Y_VERTICES];

        topVerticesIndex = new int[numXVertices]; // store the surface points so they can be displaced easily

        for (int y = 0; y < NUM_Y_VERTICES; y++)
        {
            for (int x = 0; x < numXVertices; x++)
            {
                // Normalize the horizontal index, scale it by the width, and center it at x = 0
                float xPos = (x / (float)(numXVertices - 1)) * width - width / 2;
                // Same with the y
                float yPos = (y / (float)(NUM_Y_VERTICES - 1)) * height - height / 2;


                vertices[y * numXVertices + x] = new Vector3(xPos, yPos, 0f);

                // If the vertex is a top vertex, record it
                if (y == NUM_Y_VERTICES - 1)
                {
                    topVerticesIndex[x] = y * numXVertices + x;
                }
            }
        }

        // Use the vertices to make triangles
        int[] triangles = new int[(numXVertices - 1) * (NUM_Y_VERTICES - 1) * 6];
        int index = 0;

        for (int y = 0; y < NUM_Y_VERTICES - 1; y++)
        {
            for (int x = 0; x < numXVertices - 1; x++)
            {
                int bottomLeft = y * numXVertices + x;
                int bottomRight = bottomLeft + 1;
                int topLeft = bottomLeft + numXVertices;
                int topRight = topLeft + 1;

                // First triangle
                triangles[index++] = bottomLeft;
                triangles[index++] = topLeft;
                triangles[index++] = bottomRight;

                // Second triangle
                triangles[index++] = bottomRight;
                triangles[index++] = topLeft;
                triangles[index++] = topRight;
            }
        }

        // Assign UVs
        Vector2[] uvs = new Vector2[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            // Vertex positions span from -width / 2 to + width / 2 and UV coordinates range from 0 to 1, so they must be normalized
            uvs[i] = new Vector2((vertices[i].x + width / 2f) / width, (vertices[i].y + height / 2f) / height);
        }

        if (meshRenderer == null)
        {
            meshRenderer = GetComponent<MeshRenderer>();
        }

        if (meshFilter == null)
        {
            meshFilter = GetComponent<MeshFilter>();
        }

        meshRenderer.material = WaterMaterial;

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;

        mesh.RecalculateNormals();
        mesh.RecalculateTangents();

        mesh.RecalculateBounds();

        meshFilter.mesh = mesh;
    }

    private void CreateWaterPoints()
    {
        waterPoints.Clear();

        for (int i = 0; i < topVerticesIndex.Length; i++)
        {
            waterPoints.Add(new WaterPoint
            {
                pos = vertices[topVerticesIndex[i]].y,
                targetHeight = vertices[topVerticesIndex[i]].y
            }
            );
        }
    }

}

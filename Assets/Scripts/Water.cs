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
    [SerializeField] private float _springConstant = 1.4f;
    [SerializeField] private float _damping = 1.1f;
    [SerializeField] private float _spread = 6.5f;
    [SerializeField, Range(1, 10)] private int _wavePropagationIterations = 8;
    [SerializeField, Range(0f, 20f)] private float _speedMult = 5.5f;


    [Header("Force")]
    public float ForceMultiplier = 0.2f;
    [Range(1f, 50f)] public float MaxForce = 5f;

    [Header("Collision")]
    [SerializeField,  Range(1f, 10f)] private float _playerCollisionRadiusMult = 4.15f;


    [Header("Water Mesh")]

    // How many horizontal vertices make up the top and bottom rows of the water mesh (basically the resolution)
    [Range(2, 500)] public int NumXVertices = 70;
    // Width of the water
    public float Width = 10f;
    // Height of the water
    public float Height = 4f;

    public Material WaterMaterial;

    // The water should only have a top row and bottom row of vertices
    private const int NUM_Y_VERTICES = 2;

    [Header("Gizmo")]
    public Color GizmoColor = Color.white;

    private Mesh _mesh;
    private MeshRenderer _meshRenderer;
    private MeshFilter _meshFilter;

    private Vector3[] _vertices;
    private int[] _topVerticesIndex;

    private EdgeCollider2D _coll;

    private class WaterPoint
    {
        public float velocity, acceleration, pos, targetHeight;
    }
    
    private List<WaterPoint> _waterPoints = new List<WaterPoint>();

    private void Start()
    {
        _coll = GetComponent<EdgeCollider2D>();

        GenerateMesh();
        CreateWaterPoints();
    }

    private void Reset()
    {
        _coll = GetComponent<EdgeCollider2D>();
        _coll.isTrigger = true;
    }

    private void FixedUpdate()
    {
        
        // Update all of the spring positions except for the top left and top right vertices
        for (int i = 1; i < _waterPoints.Count - 1; i++)
        {
            WaterPoint point = _waterPoints[i];

            float x = point.pos - point.targetHeight;
            float acceleration = -_springConstant * x - _damping * point.velocity;
            point.pos += point.velocity * _speedMult * Time.fixedDeltaTime;

            _vertices[_topVerticesIndex[i]].y = point.pos;
            point.velocity += acceleration * _speedMult * Time.fixedDeltaTime;
        }

        // Wave propagation
        for (int j = 0; j < _wavePropagationIterations; j++)
        {
            for (int i = 1; i < _waterPoints.Count - 1; i++)
            {
                float leftDelta = _spread * (_waterPoints[i].pos - _waterPoints[i-1].pos) * _speedMult * Time.fixedDeltaTime;
                _waterPoints[i-1].velocity += leftDelta;

                float rightDelta = _spread * (_waterPoints[i].pos - _waterPoints[i+1].pos) * _speedMult * Time.fixedDeltaTime;
                _waterPoints[i+1].velocity += rightDelta;
            }
        }

        // Update the mesh
        _mesh.vertices = _vertices;
        _mesh.RecalculateBounds();
    }

    public void Splash(Collider2D collision, float force)
    {
        float radius = collision.bounds.extents.x * _playerCollisionRadiusMult;
        Vector2 center = collision.transform.position;

        // Check for water points within the circle
        for (int i = 0; i < _waterPoints.Count; i++)
        {
            Vector2 vertexWorldPos = transform.TransformPoint(_vertices[_topVerticesIndex[i]]);

            if (isPointInsideCircle(vertexWorldPos, center, radius))
            {
                _waterPoints[i].velocity = force;
            }
        }
    }
    
    private bool isPointInsideCircle(Vector2 point, Vector2 center, float radius)
    {
        float distanceSquared = (point - center).sqrMagnitude;
        return distanceSquared <= radius * radius;
    }

    public void ResetEdgeCollider()
    {
        _coll = GetComponent<EdgeCollider2D>();

        Vector2[] newPoints = new Vector2[2];

        Vector2 firstPoint = new Vector2(_vertices[_topVerticesIndex[0]].x, _vertices[_topVerticesIndex[0]].y);
        newPoints[0] = firstPoint;

        Vector2 secondPoint = new Vector2(_vertices[_topVerticesIndex[_topVerticesIndex.Length - 1]].x, _vertices[_topVerticesIndex[_topVerticesIndex.Length - 1]].y);
        newPoints[1] = secondPoint;

        _coll.offset = Vector2.zero;
        _coll.points = newPoints;
    }

    public void GenerateMesh()
    {
        _mesh = new Mesh();

        _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        // Add the vertices
        _vertices = new Vector3[NumXVertices * NUM_Y_VERTICES];

        _topVerticesIndex = new int[NumXVertices]; // store the surface points so they can be displaced easily

        for (int y = 0; y < NUM_Y_VERTICES; y++)
        {
            for (int x = 0; x < NumXVertices; x++)
            {
                // Normalize the horizontal index, scale it by the width, and center it at x = 0
                float xPos = (x / (float)(NumXVertices - 1)) * Width - Width / 2;
                // Same with the y
                float yPos = (y / (float)(NUM_Y_VERTICES - 1)) * Height - Height / 2;


                _vertices[y * NumXVertices + x] = new Vector3(xPos, yPos, 0f);

                // If the vertex is a top vertex, record it
                if (y == NUM_Y_VERTICES - 1)
                {
                    _topVerticesIndex[x] = y * NumXVertices + x;
                }
            }
        }

        // Use the vertices to make triangles
        int[] triangles = new int[(NumXVertices - 1) * (NUM_Y_VERTICES - 1) * 6];
        int index = 0;

        for (int y = 0; y < NUM_Y_VERTICES - 1; y++)
        {
            for (int x = 0; x < NumXVertices - 1; x++)
            {
                int bottomLeft = y * NumXVertices + x;
                int bottomRight = bottomLeft + 1;
                int topLeft = bottomLeft + NumXVertices;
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
        Vector2[] uvs = new Vector2[_vertices.Length];
        for (int i = 0; i < _vertices.Length; i++)
        {
            uvs[i] = new Vector2((_vertices[i].x + Width / 2f) / Width, (_vertices[i].y + Height / 2f) / Height);
        }

        if (_meshRenderer == null)
        {
            _meshRenderer = GetComponent<MeshRenderer>();
        }

        if (_meshFilter == null)
        {
            _meshFilter = GetComponent<MeshFilter>();
        }

        _meshRenderer.material = WaterMaterial;

        _mesh.vertices = _vertices;
        _mesh.triangles = triangles;
        _mesh.uv = uvs;

        _mesh.RecalculateNormals();
        _mesh.RecalculateTangents();

        _mesh.RecalculateBounds();

        _meshFilter.mesh = _mesh;
    }
    
    private void CreateWaterPoints()
    {
        _waterPoints.Clear();

        for (int i = 0; i < _topVerticesIndex.Length; i++)
        {
            _waterPoints.Add(new WaterPoint
            {
                pos = _vertices[_topVerticesIndex[i]].y, 
                targetHeight = _vertices[_topVerticesIndex[i]].y
            }
            );
        }
    }

}

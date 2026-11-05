using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEditor;
using UnityEngine.UIElements;
using UnityEditor.UIElements;


// This editor isn't strictly necessary, but it's helpful

[CustomEditor(typeof(Water))]

public class WaterEditor : Editor
{
    private Water _water;

    private void OnEnable()
    {
        _water = (Water)target;
    }

    public override VisualElement CreateInspectorGUI()
    {
        VisualElement root = new VisualElement();

        SerializedProperty iterator = serializedObject.GetIterator();

        if (iterator.NextVisible(true))
        {
            do
            {
                PropertyField field = new PropertyField(iterator);
                root.Add(field);
            } while (iterator.NextVisible(false));
        }

        // Make values  update and track undo/redo 
        root.Bind(serializedObject);

        // Button layout for water
        
        // Spacer
        root.Add(new VisualElement { style = { height = 10 } });

        // "Generate Mesh" Button
        Button generateMeshButton = new Button(() => _water.GenerateMesh())
        {
            text = "Generate Mesh"
        };
        root.Add(generateMeshButton);

        // "Place Edge Collider" Button
        Button placeEdgeColliderButton = new Button(() => _water.ResetEdgeCollider())
        {
            text = "Place Edge Collider"
        };
        root.Add(placeEdgeColliderButton);
            
        return root;
    }

    private void ChangeDimensions(ref float width, ref float height, float calculatedWidthMax, float calculatedHeightMax)
    {
        width = Mathf.Max(0.1f, calculatedWidthMax);
        height = Mathf.Max(0.1f, calculatedHeightMax);
    }

    private void OnSceneGUI()
    {
        // Draw the wireframe box
        Handles.color = _water.GizmoColor;
        Vector3 center = _water.transform.position;
        Vector3 size = new Vector3(_water.Width, _water.Height, 0.1f);
        Handles.DrawWireCube(center, size);

        // Handles for width and height
        float handleSize = HandleUtility.GetHandleSize(center) * 0.1f;
        Vector3 snap = Vector3.one * 0.1f;

        // Corner handles
        Vector3[] corners = new Vector3[4];
        corners[0] = center + new Vector3(-_water.Width / 2, -_water.Height / 2, 0); // Bottom left
        corners[1] = center + new Vector3(_water.Width / 2, -_water.Height / 2, 0); // Bottom right
        corners[2] = center + new Vector3(-_water.Width / 2, _water.Height / 2, 0); // Top left
        corners[3] = center + new Vector3(_water.Width / 2, _water.Height / 2, 0); // Top right

        EditorGUI.BeginChangeCheck();

        Vector3 newBottomLeft = Handles.FreeMoveHandle(corners[0], Quaternion.identity, handleSize, snap, Handles.CubeHandleCap);
        Vector3 newBottomRight = Handles.FreeMoveHandle(corners[1], Quaternion.identity, handleSize, snap, Handles.CubeHandleCap);
        Vector3 newTopLeft = Handles.FreeMoveHandle(corners[2], Quaternion.identity, handleSize, snap, Handles.CubeHandleCap);
        Vector3 newTopRight = Handles.FreeMoveHandle(corners[3], Quaternion.identity, handleSize, snap, Handles.CubeHandleCap);

        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(_water, "Resize Water"); // Allows Ctrl+Z to work

            // Bottom Left
            if (newBottomLeft != corners[0])
            {
                ChangeDimensions(ref _water.Width, ref _water.Height, corners[1].x - newBottomLeft.x, corners[3].y - newBottomLeft.y);
                _water.transform.position += new Vector3((newBottomLeft.x - corners[0].x) / 2, (newBottomLeft.y - corners[0].y) / 2, 0);
            }

            // Bottom Right
            if (newBottomRight != corners[1])
            {
                ChangeDimensions(ref _water.Width, ref _water.Height, newBottomRight.x - corners[0].x, corners[3].y - newBottomRight.y);
                _water.transform.position += new Vector3((newBottomRight.x - corners[1].x) / 2, (newBottomRight.y - corners[1].y) / 2, 0);
            }

            // Top Left
            if (newTopLeft != corners[2])
            {
                ChangeDimensions(ref _water.Width, ref _water.Height, corners[3].x - newTopLeft.x, newTopLeft.y - corners[0].y);
                _water.transform.position += new Vector3((newTopLeft.x - corners[2].x) / 2, (newTopLeft.y - corners[2].y) / 2, 0);
            }

            // Top Right
            if (newTopRight != corners[3])
            {
                ChangeDimensions(ref _water.Width, ref _water.Height, newTopRight.x - corners[2].x, newTopRight.y - corners[1].y);
                _water.transform.position += new Vector3((newTopRight.x - corners[3].x) / 2, (newTopRight.y - corners[3].y) / 2, 0);
            }

            // Regenerate the mesh if one of the 4 handles was dragged
            _water.GenerateMesh();

            EditorUtility.SetDirty(_water); // Tells Unity to save the change
        }
        
        Repaint();
    }
}
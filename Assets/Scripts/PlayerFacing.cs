
using UnityEngine;

public class PlayerFacing : MonoBehaviour
{
//     [SerializeField] private Transform playerVisual;
//     [SerializeField] private Transform bowPivot;
//     [SerializeField] private Camera mainCamera;

//     private void Awake()
//     {
//         if (mainCamera == null)
//             mainCamera = Camera.main;
//     }

//     private void LateUpdate()
//     {
//         if (playerVisual == null || bowPivot == null || mainCamera == null)
//             return;

//         Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
//         Plane plane = new Plane(Vector3.forward, bowPivot.position);

//         if (!plane.Raycast(ray, out float distance))
//             return;

//         Vector3 mouseWorld = ray.GetPoint(distance);

//         Vector3 scale = playerVisual.localScale;

//         if (mouseWorld.x > bowPivot.position.x)
//             scale.x = Mathf.Abs(scale.x);
//         else if (mouseWorld.x < bowPivot.position.x)
//             scale.x = -Mathf.Abs(scale.x);

//         playerVisual.localScale = scale;
//     }
}

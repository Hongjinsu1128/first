using UnityEngine;

namespace Eldoria.WorldPrototype
{
    /// <summary>
    /// Minimal single-player interaction layer for the visual prototype.
    /// Left-click the army to select it, then left-click land to issue a move order.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PrototypeArmyController : MonoBehaviour
    {
        public float moveSpeed = 8f;
        public float selectionRadius = 5.5f;
        public Camera worldCamera;
        private bool selected;
        private Vector3 destination;
        private bool hasDestination;
        private string status = "Select the army to begin.";

        private void Start()
        {
            destination = transform.position;
            if (worldCamera == null) worldCamera = Camera.main;
        }

        private void Update()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            if (worldCamera == null || !Input.GetMouseButtonDown(0)) return;

            Ray ray = worldCamera.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 1000f)) return;
            if (hit.collider.gameObject.name != "Continuous Terrain")
            {
                status = "Orders can only target visible land terrain.";
                return;
            }

            Vector3 groundPoint = hit.point;
            groundPoint.y = transform.position.y;
            if (!selected || Vector3.Distance(groundPoint, transform.position) <= selectionRadius)
            {
                if (Vector3.Distance(groundPoint, transform.position) <= selectionRadius)
                {
                    selected = true;
                    status = "Army selected. Click open land to move.";
                }
                else if (!selected)
                {
                    status = "Click near your army to select it.";
                }
                return;
            }

            destination = hit.point;
            destination.y = hit.point.y + 0.12f;
            hasDestination = true;
            status = "Move order issued.";
        }

        private void LateUpdate()
        {
            if (!hasDestination) return;
            Vector3 next = Vector3.MoveTowards(transform.position, destination, moveSpeed * Time.deltaTime);
            Ray down = new Ray(new Vector3(next.x, next.y + 30f, next.z), Vector3.down);
            if (Physics.Raycast(down, out RaycastHit ground, 80f))
                next.y = ground.point.y + 0.12f;
            transform.position = next;
            if (Vector3.Distance(transform.position, destination) < 0.35f)
            {
                hasDestination = false;
                status = "Army arrived.";
            }
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(12, 12, 310, 82), "ELDORIA — FIELD COMMAND");
            GUI.Label(new Rect(24, 38, 286, 22), "Left-click army: select");
            GUI.Label(new Rect(24, 58, 286, 22), "Left-click terrain: move selected army");
            GUI.Label(new Rect(24, 78, 286, 22), status);
        }
    }
}

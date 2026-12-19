using UnityEngine;

namespace Eldoria.WorldPrototype
{
    [DisallowMultipleComponent]
    public sealed class StrategyCameraController : MonoBehaviour
    {
        public Transform target;
        public float distance = 145f;
        public float minDistance = 32f;
        public float maxDistance = 280f;
        public float panSpeed = 52f;
        public float zoomSpeed = 8f;
        public float rotationSpeed = 100f;
        [Range(25f, 80f)] public float pitch = 54f;

        private float yaw = 42f;
        private Vector3 lastMousePosition;
        private Vector3 homePosition;
        private bool hasHomePosition;
        private Vector3 savedWorldMapTargetPosition;
        private float savedWorldMapDistance;
        private bool hasSavedWorldMapView;
        private PrototypeScreenRouter screenRouter;

        public void SetHomePosition(Vector3 worldPosition)
        {
            if (float.IsNaN(worldPosition.x) || float.IsNaN(worldPosition.y) ||
                float.IsNaN(worldPosition.z) || float.IsInfinity(worldPosition.x) ||
                float.IsInfinity(worldPosition.y) || float.IsInfinity(worldPosition.z))
                return;

            homePosition = worldPosition;
            hasHomePosition = true;
            if (target == null)
            {
                var pivot = new GameObject("Strategy Camera Target");
                target = pivot.transform;
            }
            target.position = homePosition;
        }

        public void FocusHome()
        {
            if (!hasHomePosition) return;
            if (target == null)
            {
                var pivot = new GameObject("Strategy Camera Target");
                target = pivot.transform;
            }
            target.position = homePosition;
        }

        public void EnterDomesticView(Vector3 settlementPosition)
        {
            if (target == null)
            {
                var pivot = new GameObject("Strategy Camera Target");
                target = pivot.transform;
            }
            if (!hasSavedWorldMapView)
            {
                savedWorldMapTargetPosition = target.position;
                savedWorldMapDistance = distance;
                hasSavedWorldMapView = true;
            }
            target.position = settlementPosition;
            distance = 24f;
        }

        public void ExitDomesticView()
        {
            if (!hasSavedWorldMapView) return;
            if (target == null)
            {
                var pivot = new GameObject("Strategy Camera Target");
                target = pivot.transform;
            }
            target.position = savedWorldMapTargetPosition;
            distance = savedWorldMapDistance;
            hasSavedWorldMapView = false;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            if (screenRouter == null) screenRouter = FindFirstObjectByType<PrototypeScreenRouter>();
            bool worldMapActive = screenRouter == null || screenRouter.IsWorldMap;

            // The domestic screen still uses the campaign camera as its backdrop.
            // Always apply the camera pose; only accept map navigation input on the map.
            if (worldMapActive)
            {
                if (Input.GetKeyDown(KeyCode.H)) FocusHome();

                float dt = Time.unscaledDeltaTime;
                float move = panSpeed * Mathf.Max(0.35f, distance / 45f) * dt;
                Vector3 forward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                Vector3 right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) target.position += forward * move;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) target.position -= forward * move;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) target.position += right * move;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) target.position -= right * move;

                if (Input.GetMouseButtonDown(2)) lastMousePosition = Input.mousePosition;
                if (Input.GetMouseButton(2))
                {
                    Vector3 delta = Input.mousePosition - lastMousePosition;
                    target.position -= right * (delta.x * move * 0.018f);
                    target.position -= forward * (delta.y * move * 0.018f);
                    lastMousePosition = Input.mousePosition;
                }

                if (Input.GetMouseButton(1))
                    yaw += Input.GetAxis("Mouse X") * rotationSpeed * dt;

                distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y * zoomSpeed, minDistance, maxDistance);
            }

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            transform.position = target.position - rotation * Vector3.forward * distance;
            transform.rotation = rotation;
        }
    }
}

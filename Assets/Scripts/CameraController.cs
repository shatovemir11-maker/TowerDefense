using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("Перемещение")]
    [SerializeField] private float panSpeed = 14f;
    [SerializeField] private float edgePanSpeed = 10f;
    [SerializeField] private float edgeMargin = 20f;

    [Header("Зум")]
    [SerializeField] private float zoomSpeed = 4f;
    [SerializeField] private float minZoom = 5f;
    [SerializeField] private float maxZoom = 16f;

    [Header("Границы карты")]
    [SerializeField] private bool clampToBounds = true;
    [SerializeField] private Vector2 minBounds = new Vector2(-15f, -8f);
    [SerializeField] private Vector2 maxBounds = new Vector2(15f, 8f);

    private Camera _cam;

    private void Awake()
    {
        _cam = GetComponent<Camera>();
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsEnded)
            return;

        // 1. Клавиатура (WASD / стрелки)
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 move = new Vector3(h, v, 0f).normalized * panSpeed * Time.unscaledDeltaTime;

        // 2. Прокрутка у краёв экрана (не срабатывает при зажатой мыши)
        Vector3 mouse = Input.mousePosition;
        bool mouseInside = mouse.x >= 0 && mouse.x <= Screen.width &&
                           mouse.y >= 0 && mouse.y <= Screen.height;

        if (mouseInside && !Input.GetMouseButton(0) && !Input.GetMouseButton(1))
        {
            Vector3 edge = Vector3.zero;
            if (mouse.x < edgeMargin) edge.x -= 1f;
            if (mouse.x > Screen.width - edgeMargin) edge.x += 1f;
            if (mouse.y < edgeMargin) edge.y -= 1f;
            if (mouse.y > Screen.height - edgeMargin) edge.y += 1f;

            move += edge.normalized * edgePanSpeed * Time.unscaledDeltaTime;
        }

        transform.position += move;

        // 3. Зум колесом мыши
        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.01f && _cam != null && _cam.orthographic)
        {
            _cam.orthographicSize = Mathf.Clamp(
                _cam.orthographicSize - scroll * zoomSpeed,
                minZoom, maxZoom);
        }

        // 4. Ограничение по границам и фиксация Z = -10
        Vector3 pos = transform.position;
        if (clampToBounds)
        {
            pos.x = Mathf.Clamp(pos.x, minBounds.x, maxBounds.x);
            pos.y = Mathf.Clamp(pos.y, minBounds.y, maxBounds.y);
        }
        pos.z = -10f;
        transform.position = pos;
    }
}
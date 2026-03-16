using UnityEngine;

public class CameraFollow2D : MonoBehaviour
{
    public Transform target;
    public float smooth = 10f;
    public Vector3 offset = new Vector3(0f, 0f, -10f);
    public float verticalSmooth = 6f;
    public float verticalDeadZone = 0.75f;
    public float cameraSize = 6.5f;

    private Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam != null && cam.orthographic)
            cam.orthographicSize = cameraSize;
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desired = target.position + offset;
        Vector3 p = transform.position;
        p.x = Mathf.Lerp(p.x, desired.x, smooth * Time.deltaTime);

        float deltaY = desired.y - p.y;
        if (Mathf.Abs(deltaY) > verticalDeadZone)
            p.y = Mathf.Lerp(p.y, desired.y, verticalSmooth * Time.deltaTime);

        p.z = desired.z;
        transform.position = p;
    }
}

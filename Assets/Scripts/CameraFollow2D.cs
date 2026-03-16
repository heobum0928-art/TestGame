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
        cam = GetComponent<Camera>();// 이 오브젝트의 카메라를 찾음 
        if (cam != null && cam.orthographic) // 카메라가 실제로 있고, 2D 직교 카메라인지 확인
            cam.orthographicSize = cameraSize;// 보이는 범위를 셋팅
    }

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desired = target.position + offset;// 카메라가 최종적으로 가고 싶은 위치 
        Vector3 p = transform.position;//현재 카메라 위치를 복사해옴
        p.x = Mathf.Lerp(p.x, desired.x, smooth * Time.deltaTime);//카메라의 현재 X를 목표 X까지 한번에 이동 시키지 않고 ,조금씩 부드럽게 따라가게함
        //smooth가 크면 빨리 따라가고, 작으면 느리게 따라감

        float deltaY = desired.y - p.y; // 현재 카메라 y와 목표 y차이를 계산함 결국 세로로 얼마나 떨어져 있음을 계산
        if (Mathf.Abs(deltaY) > verticalDeadZone)//Y축 데드존 차이가 작으면 카메라 Y는 움직이지 X 차이가 충분히 크면 그때만 부드럽게 따라감
            p.y = Mathf.Lerp(p.y, desired.y, verticalSmooth * Time.deltaTime);

        p.z = desired.z; // 카메라의 깊이(z)를 원하는 값으로 고정
        transform.position = p;// 지금까지 계산한 값을 실제 카메라 위치로 이동
    }
}

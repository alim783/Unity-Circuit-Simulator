using UnityEngine;

public class CameraController : MonoBehaviour
{
    public float panSpeed = 20f;
    public float zoomSpeed = 500f;

    void Update()
    {
        // Движение на WASD
        Vector3 pos = transform.position;
        if (Input.GetKey(KeyCode.W)) pos.z += panSpeed * Time.deltaTime;
        if (Input.GetKey(KeyCode.S)) pos.z -= panSpeed * Time.deltaTime;
        if (Input.GetKey(KeyCode.A)) pos.x -= panSpeed * Time.deltaTime;
        if (Input.GetKey(KeyCode.D)) pos.x += panSpeed * Time.deltaTime;

        // Зум колесиком мыши
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        pos.y -= scroll * zoomSpeed * Time.deltaTime;
        pos.y = Mathf.Clamp(pos.y, 5f, 25f); // Ограничиваем высоту

        transform.position = Vector3.Lerp(transform.position, pos, Time.deltaTime * 5f);
    }
}
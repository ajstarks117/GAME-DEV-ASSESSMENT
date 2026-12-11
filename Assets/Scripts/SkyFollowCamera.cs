using UnityEngine;

public class SkyFollowCamera : MonoBehaviour
{
    public Transform cam;

    void LateUpdate()
    {
        if (cam == null) return;
        transform.position = new Vector3(cam.position.x, cam.position.y, transform.position.z);
    }
}

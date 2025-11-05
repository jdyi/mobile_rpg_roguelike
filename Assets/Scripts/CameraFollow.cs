using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    private Transform target;
    
    void Start()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            target = player.transform;
            Debug.Log("Camera found player target");
        }
        else
        {
            Debug.Log("Camera could not find player");
        }
    }
    
    void LateUpdate()
    {
        if (target != null)
        {
            transform.position = new Vector3(target.position.x, target.position.y, -10);
        }
    }
}
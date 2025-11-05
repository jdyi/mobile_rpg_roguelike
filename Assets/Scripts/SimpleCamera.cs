using UnityEngine;

public class SimpleCamera : MonoBehaviour
{
    private Transform target;
    
    void Start()
    {
        // Find player automatically every time
        RoguelitePlayer player = FindFirstObjectByType<RoguelitePlayer>();
        if (player != null)
        {
            target = player.transform;
            Debug.Log("Camera found and locked onto player");
        }
    }
    
    void LateUpdate()
    {
        // Keep finding player if we don't have one
        if (target == null)
        {
            RoguelitePlayer player = FindFirstObjectByType<RoguelitePlayer>();
            if (player != null)
                target = player.transform;
        }
        
        if (target != null)
        {
            transform.position = new Vector3(target.position.x, target.position.y, -10);
        }
    }
}
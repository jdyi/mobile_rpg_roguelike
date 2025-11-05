using UnityEngine;

public class SimpleBullet : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        SimpleEnemy enemy = other.GetComponent<SimpleEnemy>();
        if (enemy != null)
        {
            enemy.TakeDamage(20);
            Destroy(gameObject);
        }
    }
}
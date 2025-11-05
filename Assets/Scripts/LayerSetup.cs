using UnityEngine;

public class LayerSetup : MonoBehaviour
{
    void Awake()
    {
        SetupLayers();
    }
    
    void SetupLayers()
    {
        // This script helps ensure layers exist
        // In Unity, you manually create layers in Tags & Layers
        // But this script can help identify what layers we need
        
        Debug.Log("Required Layers:");
        Debug.Log("- Default (0) - Player");
        Debug.Log("- Enemy (8) - Enemies");
        
        // Set enemy objects to Enemy layer
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (GameObject enemy in enemies)
        {
            enemy.layer = 8; // Enemy layer
        }
    }
}
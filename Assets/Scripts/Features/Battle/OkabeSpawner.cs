using UnityEngine;

public class OkabeSpawner : MonoBehaviour
{
    public GameObject okabePrefab;
    public int count = 10000;
    public int columns = 100;
    public float spacing = 2f;
    
    private void Start()
    {
        int rows = Mathf.CeilToInt((float)count / columns);
        float width = (columns - 1) * spacing;
        float length = (rows - 1) * spacing;
        float offsetX = width / 2f;
        float offsetZ = length / 2f;
        
        for (int i = 0; i < count; i++)
        {
            int x = i % columns;
            int z = i / columns;

            Vector3 position = new Vector3(
                x * spacing - offsetX,
                0,
                z * spacing - offsetZ
            );

            Instantiate(okabePrefab, position, Quaternion.identity);
        }
    }
}

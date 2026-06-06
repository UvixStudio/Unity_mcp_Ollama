using UnityEngine;
using UnityEditor;

public class DuplicateBasketballsEditor : EditorWindow
{
    [MenuItem("Tools/Duplicate Basketballs")]
    static void DuplicateBalls()
    {
        // Find the original BallLP
        GameObject originalBall = GameObject.Find("BallLP");
        
        if (originalBall == null)
        {
            EditorUtility.DisplayDialog("Error", "Could not find BallLP in the scene!", "OK");
            return;
        }
        
        // Predefined positions for 10 balls
        Vector3[] positions = new Vector3[]
        {
            new Vector3(-3f, 5f, -2f),
            new Vector3(2f, 7f, 1f),
            new Vector3(0f, 6f, 3f),
            new Vector3(-2f, 8f, 0f),
            new Vector3(3f, 4f, -1f),
            new Vector3(1f, 9f, 2f),
            new Vector3(-1f, 5.5f, -3f),
            new Vector3(2.5f, 6.5f, -2f),
            new Vector3(-2.5f, 7.5f, 1f),
            new Vector3(0.5f, 8.5f, 0f)
        };
        
        int count = 0;
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject newBall = Instantiate(originalBall, positions[i], originalBall.transform.rotation);
            newBall.name = $"BallLP_{i + 1}";
            
            // Keep same parent as original
            if (originalBall.transform.parent != null)
            {
                newBall.transform.parent = originalBall.transform.parent;
            }
            
            count++;
        }
        
        EditorUtility.DisplayDialog("Success", $"Created {count} basketball copies!", "OK");
        Debug.Log($"Successfully duplicated {count} basketballs!");
    }
}

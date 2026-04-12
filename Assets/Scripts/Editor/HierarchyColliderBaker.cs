using UnityEditor;
using UnityEngine;

public static class HierarchyColliderBaker
{
    [MenuItem("Tools/Collision/Add Colliders To Selected Hierarchy")]
    private static void AddCollidersToSelectedHierarchy()
    {
        GameObject root = Selection.activeGameObject;
        if (root == null)
        {
            Debug.LogWarning("Select a root GameObject in the Hierarchy first (for example: Demo).");
            return;
        }

        int addedMeshColliders = 0;
        int addedBoxColliders = 0;
        int skippedExisting = 0;

        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        Undo.SetCurrentGroupName("Add Colliders To Hierarchy");

        foreach (Transform t in all)
        {
            if (t.GetComponent<Collider>() != null)
            {
                skippedExisting++;
                continue;
            }

            MeshFilter meshFilter = t.GetComponent<MeshFilter>();
            if (meshFilter != null && meshFilter.sharedMesh != null)
            {
                Undo.AddComponent<MeshCollider>(t.gameObject);
                addedMeshColliders++;
                continue;
            }

            if (t.GetComponent<Renderer>() != null)
            {
                Undo.AddComponent<BoxCollider>(t.gameObject);
                addedBoxColliders++;
            }
        }

        EditorUtility.SetDirty(root);
        Debug.Log(
            "Collider bake finished for '" + root.name + "'. " +
            "Added MeshColliders: " + addedMeshColliders + ", " +
            "Added BoxColliders: " + addedBoxColliders + ", " +
            "Skipped existing: " + skippedExisting + "."
        );
    }

    [MenuItem("Tools/Collision/Add Colliders To Selected Hierarchy", true)]
    private static bool ValidateAddCollidersToSelectedHierarchy()
    {
        return Selection.activeGameObject != null;
    }
}

using UnityEngine;

public class PatrolRoute : MonoBehaviour
{
    public Transform[] waypoints;

    void OnValidate()
    {
        if (waypoints.Length == 0 && transform.childCount > 0)
        {
            waypoints = new Transform[transform.childCount];
            for (int i = 0; i < transform.childCount; i++)
                waypoints[i] = transform.GetChild(i);
        }
    }
}

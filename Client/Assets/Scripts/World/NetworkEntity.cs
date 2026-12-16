using SessionScape.Main.Protocol.Messages;
using System.Collections.Generic;
using UnityEngine;

public class NetworkEntity : MonoBehaviour
{
    [SerializeField] private float movementSpeed = 1.67f;
    [SerializeField] private float sprintSpeed = 3.34f;

    private Vector3 networkPosition;
    private Vector3 visualPosition;

    private readonly Queue<Vector3> visualPath = new();

    private bool initialized;
    private bool isSprinting;

    public bool IsRunning => isSprinting;

    void Update()
    {
        if (visualPath.Count == 0)
            return;

        float currentSpeed = isSprinting
            ? sprintSpeed
            : movementSpeed;

        Vector3 target = visualPath.Peek();

        // A diagonal step takes the server one tick, same as a straight one.
        float dx = Mathf.Abs(target.x - visualPosition.x);
        float dz = Mathf.Abs(target.z - visualPosition.z);
        float longestAxis = Mathf.Max(dx, dz);
        if (longestAxis > 0.001f)
            currentSpeed *= Mathf.Sqrt(dx * dx + dz * dz) / longestAxis;

        visualPosition = Vector3.MoveTowards(
            visualPosition,
            target,
            currentSpeed * Time.deltaTime);

        transform.position = visualPosition;

        if (visualPosition == target)
        {
            visualPath.Dequeue();
        }
    }

    public void SetPath(Waypoint[] path)
    {
        // The new path starts where the server is. If the model is still behind that,
        // finish the old steps up to it first so it does not cut through walls.
        var catchUp = new List<Vector3>(visualPath);
        int serverIndex = catchUp.FindIndex(p =>
            Mathf.Approximately(p.x, networkPosition.x) && Mathf.Approximately(p.z, networkPosition.z));

        visualPath.Clear();

        for (int i = 0; i <= serverIndex; i++)
            visualPath.Enqueue(catchUp[i]);

        foreach (Waypoint waypoint in path)
        {
            visualPath.Enqueue(new Vector3(
                    waypoint.X + 0.5f,
                    waypoint.Y,
                    waypoint.Z + 0.5f));
        }
    }

    public void SetNetworkPosition(Vector3 newPosition)
    {
        networkPosition = newPosition;

        if (!initialized)
        {
            visualPosition = newPosition;
            transform.position = newPosition;
            initialized = true;
        }
    }

    public void SetSprinting(bool sprinting)
    {
        isSprinting = sprinting;
    }
}
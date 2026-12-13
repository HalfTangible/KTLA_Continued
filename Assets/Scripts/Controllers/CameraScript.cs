using UnityEngine;

public class CameraScript : MonoBehaviour
{
    //Goal: make the camera follow the player just a bit behind.
    public GameObject targetToFollow;
    public float maxOffset;
    [Tooltip("Follow speed in units per second. 6 matches the old 0.1 units-per-frame step at 60fps.")]
    public float speed = 6f;

    void Reset()
    {
        speed = 6f;
    }

    void Start()
    {
        ResolveTarget();
    }

    void ResolveTarget()
    {
        if (targetToFollow == null)
            targetToFollow = GameObject.Find("Player");
    }

    void Update()
    {
        ResolveTarget();
        if (targetToFollow == null)
            return;

        moveTowards(targetToFollow);
    }

    void moveTowards(GameObject target)
    {
        Vector3 playerPos = target.transform.position;
        Vector3 newPos = new Vector3(playerPos.x, playerPos.y, -10f);
        transform.position = Vector3.MoveTowards(transform.position, newPos, speed * Time.deltaTime);
    }
}

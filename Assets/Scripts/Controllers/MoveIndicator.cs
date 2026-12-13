using UnityEngine;

public class MoveIndicator : MonoBehaviour
{
    private Camera mainCam;
    private Vector3 mousePos;
    private Transform playerPos;

    void Start()
    {
        mainCam = Camera.main;

        GameObject playerObject = GameObject.Find("Player");
        if (playerObject != null)
            playerPos = playerObject.transform;
    }

    void Update()
    {
        if (PauseMenu.BlocksGameplay || Time.timeScale <= 0f)
            return;

        if (playerPos == null)
            return;

        if (mainCam == null)
            mainCam = Camera.main;
        if (mainCam == null)
            return;

        mousePos = mainCam.ScreenToWorldPoint(Input.mousePosition);

        Vector3 rotation = mousePos - transform.position;

        float rotZ = Mathf.Atan2(rotation.y, rotation.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(playerPos.rotation.x, playerPos.rotation.y, rotZ - 90f);
    }
}

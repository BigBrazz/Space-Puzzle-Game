using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FirstPersonCam : MonoBehaviour
{ 
    [SerializeField] private float mouseSensitivity = 300f; 
    [SerializeField] private Transform playerBody; 

    private float verticalRotation = 0f;

    // Update is called once per frame
    private void Update()
    {
        if (!GameUI.IsPlaying)
            return;

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime; 
        playerBody.Rotate(Vector3.up * mouseX); 

        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -90f, 90f); 
        transform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Mirror;

[RequireComponent(typeof(CharacterController))]

[RequireComponent(typeof(Player))]
public class PlayerController : NetworkBehaviour
{
    public float walkingSpeed = 7.5f;
    public float runningSpeed = 11.5f;
    public float jumpSpeed = 8.0f;
    public float gravity = 20.0f;
    public Camera playerCamera;
    
    
    public float lookSpeed = 2.0f;
    public float lookXLimit = 45.0f;
     
    public HealthBar healthBar;

    // Player attributes

    [SerializeField]
    string remoteLayerName = "RemotePlayer";


    CharacterController characterController;
    Vector3 moveDirection = Vector3.zero;
    float rotationX = 0;

    [HideInInspector]
    public bool canMove = true;

    void Start()
    {
        
        if (!isLocalPlayer)
        {
            playerCamera.gameObject.SetActive(false);
            AssignRemoteLayer();
        }
        characterController = GetComponent<CharacterController>();


        // Lock cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;


        // Add tag to player
        gameObject.tag = "Player";



        // Check for player class and change attributes accordingly




        //healthBar
        /*
        
        healthBar.SetHealth(health);
        healthBar.SetMaxHealth(maxHealth);
        */
        

    }
    public override void OnStartClient()
    {
        base.OnStartClient();

        string _netID = GetComponent<NetworkIdentity>().netId.ToString();
        Player _player = GetComponent<Player>();
        GameManager.RegisterPlayer(_netID, _player);
    }
    void AssignRemoteLayer() 
    {
        gameObject.layer = LayerMask.NameToLayer(remoteLayerName);
    }


    void Update()
    {
        if (!isLocalPlayer)
        {
            return;
        }

        // We are grounded, so recalculate move direction based on axes
        Vector3 forward = transform.TransformDirection(Vector3.forward);
        Vector3 right = transform.TransformDirection(Vector3.right);
        // Press Left Shift to run
        bool isRunning = Input.GetKey(KeyCode.LeftShift);
        float curSpeedX = canMove ? (isRunning ? runningSpeed : walkingSpeed) * Input.GetAxis("Vertical") : 0;
        float curSpeedY = canMove ? (isRunning ? runningSpeed : walkingSpeed) * Input.GetAxis("Horizontal") : 0;
        float movementDirectionY = moveDirection.y;
        moveDirection = (forward * curSpeedX) + (right * curSpeedY);

        if (Input.GetButton("Jump") && canMove && characterController.isGrounded)
        {
            moveDirection.y = jumpSpeed;
        }
        else
        {
            moveDirection.y = movementDirectionY;
        }

        // Apply gravity. Gravity is multiplied by deltaTime twice (once here, and once below
        // when the moveDirection is multiplied by deltaTime). This is because gravity should be applied
        // as an acceleration (ms^-2)
        if (!characterController.isGrounded)
        {
            moveDirection.y -= gravity * Time.deltaTime;
        }

        // Move the controller
        characterController.Move(moveDirection * Time.deltaTime);

        // Player and Camera rotation
        if (canMove)
        {
            rotationX += -Input.GetAxis("Mouse Y") * lookSpeed;
            rotationX = Mathf.Clamp(rotationX, -lookXLimit, lookXLimit);
            playerCamera.transform.localRotation = Quaternion.Euler(rotationX, 0, 0);
            transform.rotation *= Quaternion.Euler(0, Input.GetAxis("Mouse X") * lookSpeed, 0);
        }

        //changing values based on current guns and shooting accordingly

        /*
        ammoDisplay.text = ammo.ToString() + "/" + maxAmmo.ToString();

        if(maxAmmo != 0)
        {
            reloadClip();    
        }
        */
        
        
    }

    /*
    IEnumerator reloadGun()
    {
        yield return new WaitForSeconds(5);
    }
    */

    /*
    void reloadClip(){
            if(ammo == 0 && maxAmmo > 0){
                StartCoroutine("reloadGun");
            if(maxAmmo < clip){
                ammo = maxAmmo;
                maxAmmo = 0;
            }
            else{
            maxAmmo = maxAmmo - clip;
            ammo = clip;
            }
        }
    }
    */


}
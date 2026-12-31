using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using Mirror;

public class PlayerShoot : NetworkBehaviour
{

    [SerializeField]
    private Camera cam;

    [SerializeField]
    private LayerMask mask;
    
    [SerializeField]
    private GameObject isReloadingText;

    [SerializeField]
    private GameObject Hitmarker;

    public PlayerWeapon powerBlaster;
    public Shotgun shotgun;
    public Railgun railgun;
    public RocketLauncher rocketLauncher;

    private const string PLAYER_TAG = "Player";
    public Player player;
    public bool isReloading = false;
    public Text reloadText;

    public int activeGun = 4;

    public GameObject bullet;
    public int velocity = 100;
    public GameObject shootSpot;
    
    private AudioSource clip;

    void Start(){
        Hitmarker.SetActive(false);
        isReloadingText.SetActive(false);
        clip = GetComponent<AudioSource>();
    }

    // Update is called once per frame
    void Update()
    {

        if (player.ammo == 0 && player.maxAmmo == 0){
            reloadText.text = "NO AMMO";
        }
        else{
            reloadText.text = "Reloading";
        }


        if (player.ammo == 0){
            isReloadingText.SetActive(true);
            isReloading = true;
            Invoke("reloadClip", 2.5f);
            }


        if (Input.GetButtonDown("Fire1") &&  isReloading == false) 
        {
            if (activeGun == 1)
            {
                //Debug.Log("??????");
                ShootPowerBlaster();
                player.ammo -= 1;
                
            }
            if (activeGun == 2) 
            {
                ShootShotGun();
                player.ammo -= 5;
                
            }
            if (activeGun == 3) 
            {
                ShootRailGun();
                player.ammo -= 1;

            }
            if (activeGun == 4) 
            {
                ShootRocketLauncher();
                player.ammo -= 3;
            }
            clip.Play();
        }
        
    }



    [Client]
    void ShootPowerBlaster() 
    {
        if (!isLocalPlayer) 
        {
            return;
        }

        RaycastHit _hit;
       if (Physics.Raycast(cam.transform.position, cam.transform.forward, out _hit, powerBlaster.range, mask)) 
       {
            
            if (_hit.collider.tag == PLAYER_TAG) 
            {
                Hitmarker.SetActive(true);
                CmdPlayerShot(_hit.collider.name, powerBlaster.damage);
                Invoke("Hitmark", 1);
            }
       }

    }
    [Client]
    void ShootShotGun() 
    {
        if (!isLocalPlayer) 
        {
            return;
        }

        RaycastHit _hit;
        int numOfBullets = 10;

        for (int i = 0; i < numOfBullets; i++) 
        {
            if (Physics.Raycast(cam.transform.position,cam.transform.forward, out _hit, shotgun.range, mask))
            {

                if (_hit.collider.tag == PLAYER_TAG)
                {
                    Hitmarker.SetActive(true);
                    CmdPlayerShot(_hit.collider.name, shotgun.damage);
                    Invoke("Hitmark", 1);
                    }
            }

        }
    }

    [Client]
    void ShootRailGun() 
    {
        if (!isLocalPlayer) 
        {
            return;
        }

        RaycastHit _hit;

        
        for (int i = 0; i < railgun.maxBullets; i++) 
        {
            float timer = 0;

            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out _hit, railgun.range, mask)) 
            {
                Debug.DrawRay(cam.transform.position, cam.transform.forward, Color.red);
                if (_hit.collider.tag == PLAYER_TAG) 
                {
                    Hitmarker.SetActive(true);
                    CmdPlayerShot(_hit.collider.name, railgun.damage);
                    Invoke("Hitmark", 1);
                }
            }
            if (timer != 0.5) 
            {
                timer += Time.deltaTime;
            }
        }
    }

    [Client]
    void ShootRocketLauncher() 
    {
        if (!isLocalPlayer) 
        {
            return;
        }
        Hitmarker.SetActive(true);
        GameObject rocketLauncherBullet = Instantiate(bullet, shootSpot.transform.position, Quaternion.identity);
        rocketLauncherBullet.GetComponent<Rigidbody>().AddRelativeForce(transform.forward * velocity);
        NetworkServer.Spawn(rocketLauncherBullet);
        Invoke("Hitmark", 1);

        

        
    }

    private void OnCollisionEnter(Collision collision)
    {

        //if (collision.gameObject.tag == "Bullet") 
        //{
        //    CmdPlayerShot(rocketLauncher.name, rocketLauncher.damage);
        //}
    }

    void reloadClip(){
            if(player.ammo == 0 && player.maxAmmo > 0){
            if(player.maxAmmo < player.clip){
                player.ammo = player.maxAmmo;
                player.maxAmmo = 0;
            }
            else{
            player.maxAmmo = player.maxAmmo - player.clip;
            player.ammo = player.clip;
            }
        }
        isReloading = false;
        isReloadingText.SetActive(false);
    }





    [Command]
    void CmdPlayerShot(string _playerID, int _damage) 
    {
        Debug.Log(_playerID + "Has been shot");

        Player _player = GameManager.GetPlayer(_playerID);
        _player.RpcTakeDamage(_damage);

    }

    void Hitmark(){
        Hitmarker.SetActive(false);
    }



}

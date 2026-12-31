using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShotgunPickup : MonoBehaviour
{
    public float respawnTime = 25;
    private Player p;
    private PlayerShoot ps;



    // Start is called before the first frame update
    void Start()
    {
        
    }

    void OnTriggerEnter(Collider other)
    {
        // Check if collided object is player
        if (other.gameObject.tag == "Player")
        {
            this.gameObject.SetActive(false);


            // Update player information
            p = other.gameObject.GetComponent<Player>();
            ps = other.gameObject.GetComponent<PlayerShoot>();

            ps.activeGun = 2;
            p.ammo = 5;
            p.maxAmmo = 20;
            p.clip = 5;

        }
        Invoke("Respawn", respawnTime);
    }
    // Respawn object
    void Respawn()
    {
        this.gameObject.SetActive(true);
    }            
}

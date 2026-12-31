using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RailgunPickup : MonoBehaviour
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
            ps.activeGun = 3;
            p.ammo = 10;
            p.maxAmmo = 30;
            p.clip = 10;

        }
        Invoke("Respawn", respawnTime);
    }
    // Respawn object
    void Respawn()
    {
        this.gameObject.SetActive(true);
    }            
}


using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PowerBlasterPickup : MonoBehaviour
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

            ps.activeGun = 1;
            p.ammo = 30;
            p.maxAmmo = 200;
            p.clip = 30;

        }
        Invoke("Respawn", respawnTime);
    }
    // Respawn object
    void Respawn()
    {
        this.gameObject.SetActive(true);
    }            
}
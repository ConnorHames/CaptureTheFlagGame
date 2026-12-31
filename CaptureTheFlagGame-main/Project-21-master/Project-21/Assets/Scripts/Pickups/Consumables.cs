using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Consumables : MonoBehaviour
{
    // Identity based
    public float type = 0, respawnTime = 25;
    public int quantity = 75;

    // Movement
    public float speedH, speedV = 0.2f, min = 80, max = 100, bobHigh, bobLow;

    // Extra
    private Player p; // Script of player

    void Start()
    {

        speedH = Random.Range(min, max); // Choose random rotation speed

        bobLow = transform.position.y;
        bobHigh = (transform.position.y * 1.15f) > (bobLow + 0.6f) ? (bobLow + 0.6f) : (transform.position.y * 1.15f); //Peak of float of object

    }

    void Update()
    {
        transform.Rotate(0, speedH * Time.deltaTime, 0);
        transform.Translate(0, speedV * Time.deltaTime, 0);

        // Determine if direction of vertical movement needs to flip
        float height = transform.position.y;
        speedV = height >= bobHigh ? -speedV : speedV;
        speedV = height <= bobLow ? -speedV : speedV;
    }


    // Upon consumption
    void OnTriggerEnter(Collider other)
    {
        // Check if collided object is player
        if (other.gameObject.tag == "Player")
        {
            // Temporarily hide object
            this.gameObject.SetActive(false);


            // Update player information
            p = other.gameObject.GetComponent<Player>();

            // Health
            if (type == 0)
            {
                p.health = p.health + quantity >= p.maxHealth ? p.maxHealth : p.health + quantity;
            }
            // Ammunition
            else
            {
                p.maxAmmo = p.maxAmmo + quantity >= 200 ? 200 : p.maxAmmo + quantity;
            }





            // Respawn object
            Invoke("Respawn", respawnTime);
        }

    }

    // Respawn object
    void Respawn()
    {
        this.gameObject.SetActive(true);
    }
}


using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;

public class PowerBlaster : NetworkBehaviour
{

    public GameObject powerBlasterBullet;
    public GameObject player;
    
    public float velocity = 1000f;

    // Update is called once per frame
    private void Update()
    {
        this.transform.position = player.transform.position;

        if (Input.GetButtonDown("Fire1"))
        {
            Fire();
        }
    }

    [Command]
    void Fire() 
    {
        GameObject bullet = Instantiate(powerBlasterBullet, transform.position, transform.rotation);
        bullet.GetComponent<Rigidbody>().AddRelativeForce(new Vector3(velocity, 0, 0));
        NetworkServer.Spawn(bullet);
    }
 

}

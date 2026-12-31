using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Elevator : MonoBehaviour
{
    public float speedZ, speedY = 4f, wait = 5;
    private float topY = 29.75f, botY = 2f, topZ = -11.25f,  botZ = -63f;
    private bool reached = false;

    void Start()
    {
        speedZ = speedY * 1.872f; // To arrive at roughly same time vertically and horizontally


        // Determine direction from center
        GameObject c = GameObject.Find("Center");
        if (c.transform.position.z < this.transform.position.z)
        {
            speedZ = -speedZ;
            topZ = -topZ;
            botZ = -botZ;
        }

    }


    void Update()
    {

        transform.Translate(0, speedY * Time.deltaTime, speedZ * Time.deltaTime);


        // Stop at top
        if(this.transform.position.y >= topY && Mathf.Abs(this.transform.position.z) <= Mathf.Abs(topZ))
        {
            this.transform.position = new Vector3(0f, topY, topZ);

            // Wait at top
            if (!reached)
            {
                reached = !reached;
                Invoke("Flip", wait);
            }
        }

        // Stop at bottom
        if (this.transform.position.y <= botY && Mathf.Abs(this.transform.position.z) >= Mathf.Abs(botZ))
        {
            this.transform.position = new Vector3(0f, botY, botZ);


            // Wait at bottom
            if (!reached)
            {
                reached = !reached;
                Invoke("Flip", wait);
            }
        }
    }

    void Flip()
    {
        // Flip direction
        speedY = -speedY;
        speedZ = -speedZ;
        reached = !reached;
    }

}

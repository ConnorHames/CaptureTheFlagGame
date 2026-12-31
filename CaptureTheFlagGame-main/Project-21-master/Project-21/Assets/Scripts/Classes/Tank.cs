using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Tank : MonoBehaviour
{
    public int health = 200;
    public GameObject barrier;
    public GameObject clone;
    private int timer;

    void Awake(){
        timer = 0;
    }

    void Update()
    {
        if(health > 200){
            health = 200;//keep health no higher than the max
        }
        else if(health <= 0){
            //do death later
        }
        if(Input.GetKeyUp (KeyCode.X) && timer == 0){
            Vector3 spawnLocation = new Vector3(transform.position.x + 2, transform.position.y, transform.position.z);
            clone = Instantiate(barrier, spawnLocation, transform.rotation);
            timer = 2000;//barrier is only active for 2000 frames
        }
        if(timer != 0){
            if(timer == 1){
                Destroy(clone);
                timer--;
            }
            else{
                timer--;
            }
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Spy : MonoBehaviour
{
    public int health = 50;
    public int timer = 0;
    private MeshRenderer mesh;

    void Start(){
        mesh = GetComponent<MeshRenderer>();
    }

    // Update is called once per frame
    void Update()
    {
        if(health > 50){
            health = 50;//keep health no higher than the max
        }
        else if(health <= 0){
            //do death later
        }
        if(Input.GetKeyUp(KeyCode.X) && timer == 0){
            mesh.enabled = false;
            timer = 3000;
        }
        if(timer != 0){
            if(timer == 1){
                mesh.enabled = true;
                timer--;
            }
            else{
                timer--;
            }
        }
    }
}

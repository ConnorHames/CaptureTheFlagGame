using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SetClass : MonoBehaviour
{
    public int team;
    public GameObject selection;

    void OnTriggerEnter(Collider other){
        if(other.tag == "Player"){
            Debug.Log("Collision Detected");
            Select();
        } 
    }

    void Select(){
        if(team == 1){//red team
            Debug.Log("Red Team");
            //work in progress
        }
        else{//blue team
            Debug.Log("Blue Team");
            //work in progress
        }
    }
}

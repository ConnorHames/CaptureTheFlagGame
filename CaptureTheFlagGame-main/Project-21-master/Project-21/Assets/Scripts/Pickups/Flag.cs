using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using Mirror;

public class Flag : NetworkBehaviour
{
    public int team;
    public Transform flag; // Physical flag object
    public Transform enemyFlag; // Enemies flag


    void Start()
    {
        //flag = transform.Find("Flag Object");
    }


    void OnTriggerEnter(Collider other)
    {
        // Check if collided object is player
        if (other.gameObject.tag == "Player")
        {
            int playerTeam = other.gameObject.GetComponent<Player>().team;
            bool carryFlag = other.gameObject.GetComponent<Player>().carryFlag;

            //Flag picked up
            if (playerTeam != team && flag.gameObject.activeSelf){
                flag.gameObject.SetActive(false);
                other.gameObject.GetComponent<Player>().carryFlag = true;
            }
            // Capture flag
            else if(playerTeam == team && carryFlag)
            {
                other.gameObject.GetComponent<Player>().carryFlag = false;
                enemyFlag.gameObject.SetActive(true);
                addPoint(playerTeam);

                // Check if victorious
                UnityEngine.UI.Text points = GameObject.Find("team" + team + "Points").GetComponent<UnityEngine.UI.Text>();
                int p = int.Parse(points.text);

                if(p == 10)
                {
                    NetworkManager.singleton.ServerChangeScene ("Level2");
                }
            }
        }

    }


    // Gives a single point to the given team
    void addPoint(int team)
    {
        UnityEngine.UI.Text points = GameObject.Find("team" + team + "Points").GetComponent<UnityEngine.UI.Text>();
        int p = int.Parse(points.text);
        p++;
        points.text = p.ToString();
    }
}

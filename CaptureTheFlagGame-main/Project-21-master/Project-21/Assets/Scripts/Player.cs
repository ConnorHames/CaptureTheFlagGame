using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using UnityEngine.Networking;
using UnityEngine.UI;

public class Player : NetworkBehaviour
{

    [SerializeField] GameObject uiHealth;
    [SerializeField] GameObject uiAmmo;

    [SerializeField]
    public int maxHealth;

    [SerializeField]
    public int health;

    public float maxAmmo;
    public float ammo;
    public float clip;

    public int team;
    public Material team1;
    public Material team2;
    public bool carryFlag = false;
    public Transform flag;

    public Transform redFlag;
    public Transform blueFlag;

    public int classIndex;

    public HealthBar healthBar;
    public Text ammoDisplay;

    void Start()
    {
        if(!isLocalPlayer){
            uiHealth.SetActive(false);
            uiAmmo.SetActive(false);
        }
        healthBar.SetMaxHealth(maxHealth);
        healthBar.SetHealth(maxHealth);

        redFlag = GameObject.Find("Red Flag").transform.Find("Flag Collider/Flag Object");
        blueFlag = GameObject.Find("Blue Flag").transform.Find("Flag Collider/Flag Object");


        // Change material to match team colour
        flag = transform.Find("Flag"); // Physical flag object
        if (team == 0)
        {
            this.GetComponent<MeshRenderer>().material = team1;
            flag.Find("Cloth").gameObject.GetComponent<MeshRenderer>().material = team2;
        }
        else
        {
            this.GetComponent<MeshRenderer>().material = team2;
            flag.Find("Cloth").gameObject.GetComponent<MeshRenderer>().material = team1;
        }
        flag.gameObject.SetActive(false); // Hide flag


        // Determine spawn point
        string tCol = team == 0 ? "Red" : "Blue";

        this.transform.position = Spawn(tCol);
    }

    
    
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Z)){
            classIndex++;
            if(classIndex > 3){
                classIndex = 0;
            }
            classChanger(classIndex);
        }


        ammoDisplay.text = ammo.ToString() + "/" + maxAmmo.ToString();
        healthBar.SetHealth(health);


        // Check flag status
        bool active = flag.gameObject.activeSelf;
        if (carryFlag && !active)
        {
            flag.gameObject.SetActive(true);
        }
        else if (!carryFlag && active)
        {
            flag.gameObject.SetActive(false);
        }

        // Death
        if (health <= 0)
        {
            health = maxHealth;

            if (carryFlag)
            {
                carryFlag = false;

                if (team == 0)
                {
                    blueFlag.gameObject.SetActive(true);
                }
                else if (team == 1)
                {
                    redFlag.gameObject.SetActive(true);
                }
            }
            RpcDead();
        }
    }

    private void Awake()
    {
        ammo = 30;

        // Debug stuff
        classIndex = 0;

        classChanger(classIndex);
    }


    [ClientRpc]
    public void RpcTakeDamage(int _amount)
    {
        health -= _amount;
    }

    [ClientRpc]
    void RpcDead()
    {
        // Determine spawn point
        string tCol = team == 0 ? "Red" : "Blue";

        // Respawn
        this.gameObject.SetActive(false);
        transform.position = Spawn(tCol);
        Invoke("Respawn", 2);
    }


    Vector3 Spawn(string col)
    {
        GameObject spawnPoints = GameObject.Find("Spawns/" + col);
        int num = Random.Range(1, spawnPoints.transform.childCount);

        return GameObject.Find("Spawns/" + col + "/Spawn " + num).transform.position;
    }

    void Respawn()
    {
        this.gameObject.SetActive(true);
    }

    void classChanger(int i){
        switch (i)
        {
            case 0:
            Debug.Log("Class Changed to assault");
                maxHealth = 150;
                health = 150;

                maxAmmo = 200;
                clip = 30;
                break;
            case 1:
            Debug.Log("Class Changed to tank");
                maxHealth = 300;
                health = 300;

                maxAmmo = 200;
                clip = 30;
                break;
            case 2:
            Debug.Log("Class Changed to sniper");
                maxHealth = 150;
                health = 150;

                maxAmmo = 200;
                clip = 30;
                break;
            case 3:
            Debug.Log("Class Changed to spy");
                maxHealth = 100;
                health = 100;

                maxAmmo = 200;
                clip = 30;
                break;
        }
    }
}
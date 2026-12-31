using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[System.Serializable]
public class Railgun
{

    public string name = "Railgun";
    public int damage = 5;
    public float range = 300f;
    public float fireRate = 0.5f;
    public int maxBullets = 10;

    [HideInInspector]
    public int bullets;

    public float reloadTime = 4f;

    public Railgun()
    {
        bullets = maxBullets;
    }




}
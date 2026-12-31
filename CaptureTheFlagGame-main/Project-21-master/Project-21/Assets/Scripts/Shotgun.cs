using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[System.Serializable]
public class Shotgun
{

    public string name = "Shotgun";
    public int damage = 10;
    public float range = 20f;
    public float fireRate = 0f;
    public int maxBullets = 20;
    public float maxAmmo = 20;
    public float ammo = 5;
    public float clip = 5;

    [HideInInspector]
    public int bullets;

    public float reloadTime = 1f;

    public Shotgun()
    {
        bullets = maxBullets;
    }




}
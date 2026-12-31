using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[System.Serializable]
public class RocketLauncher
{

    public string name = "RocketLauncher";
    public int damage = 40;
    public float range = 20f;
    public float fireRate = 5f;
    public int maxBullets = 3;
    public float maxAmmo = 9;
    public float ammo = 5;
    public float clip = 1;

    [HideInInspector]
    public int bullets;

    public float reloadTime = 1f;

    public RocketLauncher()
    {
        bullets = maxBullets;
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[System.Serializable]
public class PlayerWeapon
{

    public string name = "PowerBlaster";
    public int damage = 10;
    public float range = 200f;
    public float fireRate = 0f;
    public int maxBullets = 20;

    [HideInInspector]
    public int bullets;

    public float reloadTime = 1f;

    public PlayerWeapon()
    {
        bullets = maxBullets;
    }




}
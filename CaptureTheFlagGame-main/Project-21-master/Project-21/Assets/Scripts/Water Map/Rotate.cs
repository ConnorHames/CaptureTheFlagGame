using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Rotate : MonoBehaviour
{
    public float speed = 20.0f;


    void Start()
    {
        if (Random.Range(0, 2) == 0)
        {
            speed = -speed;
        }
    }


    void Update()
    {
        transform.Rotate(0.0f, speed * Time.deltaTime, 0.0f);
    }
}

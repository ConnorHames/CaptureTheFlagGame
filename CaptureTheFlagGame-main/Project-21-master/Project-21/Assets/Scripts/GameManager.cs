using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{

    private const string PLAYER_ID_PREFIX = "Player ";

    private static Dictionary<string, Player> players = new Dictionary<string, Player>();

    public static void RegisterPlayer(string _netID, Player _player) 
    {
        string _playerID = PLAYER_ID_PREFIX + _netID;
        players[_playerID] = _player;
        _player.transform.name = _playerID;

        int num = int.Parse(_netID);
        Player p = _player.gameObject.GetComponent<Player>();
        if (num % 2 == 0)
        {
            p.team = 0;
        }
        else
        {
            p.team = 1;
        }
    }
    public static Player GetPlayer (string _playerID) 
    {
        return players[_playerID];
    }
}

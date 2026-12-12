using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerUIManager : MonoBehaviour
{
    [Header("Crosshair")]
    public GameObject crosshair;

    [Header("Ammo")]
    public TextMeshProUGUI currentAmmoText;

    [Header("Health")]
    public TextMeshProUGUI currentHealth;

    BossController bossController;
    DroneManager droneManager;

    void Awake()
    {
        bossController = FindAnyObjectByType<BossController>();
        droneManager = FindAnyObjectByType<DroneManager>();
    }

    void Update()
    {
        CheckIfWin();
    }

    private void CheckIfWin()
    {
        if (bossController.isDead && droneManager.drones.Count == 0)
        {
            Application.Quit();
        }
    }
}

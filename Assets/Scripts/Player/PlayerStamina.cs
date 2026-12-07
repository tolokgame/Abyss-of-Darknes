using UnityEngine;
using UnityEngine.UI;

public class PlayerStamina : MonoBehaviour
{
    [Header("Stamina")]
    [SerializeField] private float stamina = 100f;
    [SerializeField] private float MaxStamina = 100f;
    [SerializeField] private float StaminaDrain = 10f;
    [SerializeField] private float StaminaRegen = 15f;

    [Header("Movement")]
    [SerializeField] private float WalkSpeed = 5f;
    [SerializeField] private float RunSpeed = 8f;

    [Header("UI")]
    [SerializeField] private Slider SliderStamina;

    [Header("Timer")]
    [SerializeField] private float StaminaRegenTimer = 2f;

    [Header("RunKey")]
    [SerializeField] private KeyCode RunKey = KeyCode.LeftShift;

    private float regenTimer;
    private PlayerController playerController;

    public bool IsRunning { get; private set; }

    private void Start()
    {
        playerController = GetComponent<PlayerController>();
        stamina = MaxStamina;

        if (SliderStamina != null)
        {
            SliderStamina.maxValue = MaxStamina;
            SliderStamina.value = stamina;
        }
    }

    private void Update()
    {
        bool isRunning = Input.GetKey(RunKey) && stamina > 0f;

        if (isRunning)
        {
            stamina -= StaminaDrain * Time.deltaTime;
            stamina = Mathf.Clamp(stamina, 0f, MaxStamina);
            regenTimer = 0f;

            if (playerController != null)
            {
                playerController.moveSpeed = RunSpeed;
            }
        }
        else
        {
            if (playerController != null)
            {
                playerController.moveSpeed = WalkSpeed;
            }

            regenTimer += Time.deltaTime;
            if (regenTimer >= StaminaRegenTimer)
            {
                stamina += StaminaRegen * Time.deltaTime;
                stamina = Mathf.Clamp(stamina, 0f, MaxStamina);
            }
        }

        IsRunning = Input.GetKey(RunKey) && stamina > 0f;

        if (SliderStamina != null)
        {
            SliderStamina.value = stamina;
        }
    }
}

using UnityEngine;

public class OpenDoor : MonoBehaviour
{
    [Header("Sounds")]
    [SerializeField] private AudioClip doorOpeningSound;

    private Animator doorAnimator;

    private void Start()
    {
        doorAnimator = GetComponent<Animator>();
    }

    public void OpenTheDoor()
    {
        if (doorAnimator != null)
        {
            doorAnimator.SetTrigger("Open");
            if (doorOpeningSound != null)
            {
                AudioSource.PlayClipAtPoint(doorOpeningSound, transform.position);
            }

            Debug.Log("The door opening animation was triggered.");
        }
        else
        {
            Debug.LogError("No Animator component was found on the door.");
        }
    }
}
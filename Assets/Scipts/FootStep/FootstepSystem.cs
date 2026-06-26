using UnityEngine;

namespace Just4Fun.FootStep
{
    [RequireComponent(typeof(FootstepSurfaceResolver))]
    public class FootstepSystem : MonoBehaviour
    {
        [SerializeField] private FootstepAudioDatabase audioDatabase;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private FootwearType footwear = FootwearType.Default;
        [SerializeField] private FootstepMovementState defaultMovementState = FootstepMovementState.Walk;
        [SerializeField] private float volumeMultiplier = 1f;
        [SerializeField] private CharacterController characterController;
        [SerializeField] private float runSpeedThreshold = 3.2f;
        [SerializeField] private float sprintSpeedThreshold = 5f;

        private FootstepSurfaceResolver surfaceResolver;

        private void Awake()
        {
            surfaceResolver = GetComponent<FootstepSurfaceResolver>();

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (characterController == null)
            {
                characterController = GetComponent<CharacterController>();
            }
        }

        public void PlayFootstep()
        {
            PlayFootstep(GetMovementStateFromVelocity());
        }

        public void PlayFootstep(FootstepMovementState movementState)
        {
            if (surfaceResolver == null || audioDatabase == null || audioSource == null)
            {
                return;
            }

            surfaceResolver.TryResolve(out SurfaceType surface, out _);
            if (!audioDatabase.TryGetEntry(surface, footwear, movementState, out FootstepAudioDatabase.FootstepAudioEntry entry))
            {
                return;
            }

            AudioClip clip = PickClip(entry.Clips);
            if (clip == null)
            {
                return;
            }

            float previousPitch = audioSource.pitch;
            audioSource.pitch = Random.Range(entry.PitchRange.x, entry.PitchRange.y);
            audioSource.PlayOneShot(clip, Random.Range(entry.VolumeMin, entry.VolumeMax) * volumeMultiplier);
            audioSource.pitch = previousPitch;
        }

        public void PlayLanding()
        {
            PlayFootstep(FootstepMovementState.Land);
        }

        private FootstepMovementState GetMovementStateFromVelocity()
        {
            if (characterController == null)
            {
                return defaultMovementState;
            }

            float horizontalSpeed = new Vector3(characterController.velocity.x, 0f, characterController.velocity.z).magnitude;
            if (horizontalSpeed >= sprintSpeedThreshold)
            {
                return FootstepMovementState.Sprint;
            }

            if (horizontalSpeed >= runSpeedThreshold)
            {
                return FootstepMovementState.Run;
            }

            return defaultMovementState;
        }

        private static AudioClip PickClip(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0)
            {
                return null;
            }

            return clips[Random.Range(0, clips.Length)];
        }
    }
}

using FMOD;
using FMODUnity;
using UnityEngine;
using UnityEngine.AI;

namespace HorrorAudio
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class FacilityPresence : MonoBehaviour
    {
        public FacilityGame game;
        public NavMeshData navigation;
        public GameObject body;

        internal bool Active { get; private set; }
        internal bool Investigating { get; private set; }
        internal Vector3 NoiseTarget { get; private set; }
        internal bool ReactionWindow => Investigating && Time.time < canCatchAt;
        internal const float ReactionSeconds = 2.8f;
        const float ContactSeconds = .65f;

        internal static readonly Vector3 SpawnPoint = new Vector3(9.90f,0,-13.80f);
        readonly Vector3[] patrol =
        {
            SpawnPoint, new Vector3(11.45f,0,-12.05f), new Vector3(5.74f,0,-14.03f),
            new Vector3(5.71f,0,-16.84f), new Vector3(10.98f,0,-16.89f),
            new Vector3(11.57f,0,-19.48f),new Vector3(7.46f,0,-19.37f)
        };

        NavMeshAgent agent;
        NavMeshDataInstance mesh;
        Sound sample;
        Channel voice;
        int waypoint;
        float holdUntil, investigateUntil, canCatchAt;
        float stepDistance, contactTime;
        float warningRepeatAt = -1;
        Vector3 previousPosition;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.enabled = false;
            body.SetActive(false);
        }

        internal void Arm()
        {
            if (Active || PumpStudy.Active || !navigation) return;
            mesh = NavMesh.AddNavMeshData(navigation);
            if (!NavMesh.SamplePosition(patrol[0],out var start,.8f,NavMesh.AllAreas))
            {
                mesh.Remove();
                UnityEngine.Debug.LogError("Punto di partenza della presenza fuori dalla rete dell’area di carico.",this);
                return;
            }
            transform.position = start.position;
            agent.enabled = true;
            previousPosition = transform.position;
            holdUntil = Time.time + 2.4f;
            Active = true;
            body.SetActive(true);
        }

        internal static float HearingDistance(bool crouching,bool running,bool grate)
        {
            float baseDistance = crouching ? .85f : running ? 6.2f : 2.7f;
            return baseDistance * (grate ? 1.36f : 1f);
        }

        internal void HearStep(Vector3 position,bool grate)
        {
            var player = game.player;
            if (!Active || game.Screen != FacilityGame.ScreenState.Playing || !InLoadingArea(position)) return;
            float reach = HearingDistance(player.Crouching,player.Running,grate);
            float distance = Vector3.Distance(transform.position,position);
            if (distance > reach || (distance > reach*.66f && WallBetween(position))) return;
            if (!TryRoute(position)) return;
            if (!Investigating)
            {
                canCatchAt = Time.time + ReactionSeconds;
                contactTime = 0;
                PlayStep(.72f, .78f);
                warningRepeatAt = Time.time + .26f;
            }
            Investigating = true;
            NoiseTarget = position;
            investigateUntil = Time.time + 5.2f;
            agent.speed = 2.15f;
        }

        static bool InLoadingArea(Vector3 p) => p.x > -1.39f && p.x < 12.84f && p.z > -20.59f && p.z < -10.12f;

        bool WallBetween(Vector3 target)
        {
            var from = transform.position + Vector3.up*.90f;
            var ray = target + Vector3.up*.90f - from;
            return ray.magnitude > .36f && Physics.Raycast(from,ray.normalized,ray.magnitude-.34f,~0,QueryTriggerInteraction.Ignore);
        }

        bool TryRoute(Vector3 target)
        {
            if (!NavMesh.SamplePosition(target,out var point,.65f,NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            return agent.CalculatePath(point.position,path) && path.status == NavMeshPathStatus.PathComplete && agent.SetPath(path);
        }

        void Update()
        {
            if (!Active || game.Screen != FacilityGame.ScreenState.Playing) return;
            var playerPosition = game.player.transform.position;
            if (warningRepeatAt >= 0 && Time.time >= warningRepeatAt)
            {
                warningRepeatAt = -1;
                PlayStep(.68f, .72f);
            }
            stepDistance += Vector3.Distance(previousPosition,transform.position);
            previousPosition = transform.position;
            if (stepDistance >= (Investigating ? .85f : 1.12f))
            {
                stepDistance = 0;
                PlayStep(Investigating ? .58f : .45f, UnityEngine.Random.Range(.94f,1.04f));
            }

            if (Investigating)
            {
                bool inReach = !ReactionWindow && InLoadingArea(playerPosition) &&
                    Vector3.Distance(transform.position, playerPosition) < .82f && !WallBetween(playerPosition);
                contactTime = inReach ? contactTime + Time.deltaTime : 0;
                if (contactTime >= ContactSeconds)
                {
                    game.LoseToExitPresence();
                    return;
                }
                if (Time.time < investigateUntil) return;
                Investigating = false;
                agent.ResetPath();
                holdUntil = Time.time + 1.3f;
            }

            if (Time.time < holdUntil || agent.pathPending || (agent.hasPath && agent.remainingDistance > .22f)) return;
            waypoint = (waypoint + 1) % patrol.Length;
            agent.speed = 1.27f;
            if (!TryRoute(patrol[waypoint])) holdUntil = Time.time + .6f;
        }

        void PlayStep(float volume, float pitch)
        {
            if (!sample.hasHandle())
            {
                var file = System.IO.Path.Combine(Application.streamingAssetsPath,"loading-presence.wav");
                if (RuntimeManager.CoreSystem.createSound(file,MODE._3D | MODE._3D_INVERSEROLLOFF,out sample) != RESULT.OK) return;
                sample.set3DMinMaxDistance(2.2f,20f);
            }
            if (RuntimeManager.CoreSystem.playSound(sample,default,true,out voice) != RESULT.OK) return;
            var at = RuntimeUtils.ToFMODVector(transform.position + Vector3.up*.15f);
            var velocity = new VECTOR();
            voice.set3DAttributes(ref at,ref velocity);
            voice.setVolume(volume);
            voice.setPitch(pitch);
            voice.setPaused(false);
        }

        void OnDestroy()
        {
            if (mesh.valid) mesh.Remove();
            if (voice.hasHandle()) voice.stop();
            if (sample.hasHandle()) sample.release();
        }
    }
}

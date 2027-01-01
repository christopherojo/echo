using System.Collections.Generic;
using Echo.Bosses;
using Echo.Enemies;
using Echo.Menus;
using Echo.Player;
using Echo.Session;
using Echo.UI;
using UnityEngine;

namespace Echo.Audio
{
    /// <summary>
    /// Dual looping stereo music player attached automatically by <see cref="SoundPlayer.Attach"/>.
    /// Plays the active scene's original biome theme, crossfades seamlessly into <see cref="MusicTrack.Boss"/> over
    /// 1.8 s when a boss fight starts (<see cref="BossGround.FightStarted"/>), and glides back to the biome music
    /// once the boss falls or the party resets (<see cref="BossGround.FightEnded"/>).
    /// Over it lies a tense layer that follows the fighting by itself (<see cref="FightTension"/>): no stage has to ask for it. The
    /// Awakening begins with wind and hollow notes until somebody is awake (<see cref="WakingMusic"/>).
    /// </summary>
    public sealed class MusicRig : MonoBehaviour
    {
        /// <summary>How often it looks round for enemies (s).</summary>
        const float LookEvery = 0.25f;

        /// <summary>An enemy further than this from everybody isn't in the fight (m).</summary>
        const float NearParty = 24f;

        const float BossFallVolume = 0.75f;

        /// <summary>Parts of a piece (make_pieces.py), each as long as twice its tense layer.</summary>
        const int Parts = 3;

        readonly MusicState _state = new MusicState();
        readonly FightTension _tension = new FightTension();
        readonly TenseLayer _layer = new TenseLayer();
        readonly Dictionary<PlayerController, (int Teleports, Vector3 At)> _lay = new Dictionary<PlayerController, (int, Vector3)>();
        WakingMusic _waking = new WakingMusic(asleep: false);
        PlayerJoinManager _party;
        MillHare _hare;
        AudioSource _fromSource;
        AudioSource _toSource;
        AudioSource _tenseSource;
        float _lookIn;
        int _foes;
        float _bossLeft = 1f;

        public MusicState State => _state;
        public FightTension Tension => _tension;
        public bool IsWaking => _waking.IsWaking;

        /// <summary>Where the piece that plays now is (samples), -1 without one: so others can lay themselves over it beat on beat.</summary>
        public int PieceAt => _toSource != null && _toSource.isPlaying ? _toSource.timeSamples : -1;

        void Awake()
        {
            _fromSource = CreateMusicSource();
            _toSource = CreateMusicSource();
            _tenseSource = CreateMusicSource();
            _party = GetComponent<PlayerJoinManager>();

            _state.MusicVolume = SettingsService.Current.MusicVolume / 100f;
            _state.BossTrack = MusicState.BossTrackForScene(gameObject.scene.name);
            SoundPlayer.RegisterMusic(this);

            MusicTrack initial = MusicState.TrackForScene(gameObject.scene.name);
            AudioLibrary library = AudioLibrary.Load();
            if (gameObject.scene.name == SceneNames.Awakening && _party != null && library != null && library.MusicWaking != null)
            {
                _waking = new WakingMusic(asleep: true);
                initial = MusicTrack.Waking;
            }

            if (initial != MusicTrack.None)
            {
                SetBiomeTrack(initial, immediate: true);
            }
        }

        /// <summary>See <see cref="SoundPlayer.EndWaking"/>.</summary>
        public void EndWaking() => _waking.End();

        void OnEnable()
        {
            BossGround.FightStarted += OnBossFightStarted;
            BossGround.FightEnded += OnBossFightEnded;
        }

        void OnDisable()
        {
            BossGround.FightStarted -= OnBossFightStarted;
            BossGround.FightEnded -= OnBossFightEnded;
        }

        void OnDestroy()
        {
            SoundPlayer.UnregisterMusic(this);
        }

        /// <summary>Sets the scene's underlying biome theme.</summary>
        public void SetBiomeTrack(MusicTrack track, bool immediate = false, float fade = 0f)
        {
            MusicTrack previousTo = _state.ToTrack;
            _state.SetBiomeTrack(track, immediate, fade);
            SyncSources(previousTo, immediate);
        }

        /// <summary>See <see cref="SoundPlayer.ClearForCredits"/>.</summary>
        public void ClearForCredits(float fade)
        {
            _tension.Release();
            SetBiomeTrack(MusicTrack.None, fade: fade);
            SetBossFight(false);
        }

        /// <summary>Toggles boss music override with a smooth 1.8 s crossfade.</summary>
        public void SetBossFight(bool active, bool immediate = false)
        {
            MusicTrack previousTo = _state.ToTrack;
            _state.SetBossFight(active, immediate);
            SyncSources(previousTo, immediate);
        }

        /// <summary>Updates the user Music volume scale (0..1) and applies immediately.</summary>
        public void SetMusicVolume(float volume)
        {
            _state.MusicVolume = volume;
            ApplyVolumes();
        }

        /// <summary>Briefly ducks the music bed so parries and lock bells cut through cleanly.</summary>
        public void Duck(float duckFraction = 0.35f, float holdSeconds = 0.55f)
        {
            _state.Duck(duckFraction, holdSeconds);
        }

        void OnBossFightStarted()
        {
            _tension.Release();
            _hare = FindAnyObjectByType<MillHare>();
            SetBossFight(true);
        }

        void OnBossFightEnded()
        {
            _tension.Release();
            SetBossFight(false);

            // Somebody still stands: it was won. The last stage's two fights end in scenes with sounds of their own.
            if (!BossGround.WasCalledOff && _party != null && gameObject.scene.name != SceneNames.OldCapital && PartyFight.Anyone(_party.Players, _ => true))
            {
                SoundPlayer.PlayCue(lib => lib.BossFall, volume: BossFallVolume, pitchJitter: 0f, cooldown: 1f, duckAmbience: true, rank: SoundRank.BossWarning);
                SoundPlayer.StepAside(SoundMoment.BossFall);
            }
        }

        void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;
            bool paused = GamePause.IsPaused;
            if (_party != null && !paused)
            {
                Wake(deltaTime);
                Look(deltaTime);
                _tension.Tick(deltaTime, _foes, _state.IsBossFight, _bossLeft);
                _layer.Tick(deltaTime, _state.ToTrack, _tension.Level);
                PlayLayer();
            }

            _state.Tension = _layer.Weight;
            _state.Tick(deltaTime, paused);
            ApplyVolumes();

            if (_state.FromTrack == MusicTrack.None && _fromSource.isPlaying)
            {
                _fromSource.Stop();
            }
        }

        void Wake(float deltaTime)
        {
            float walked = 0f;
            if (_waking.IsWaking)
            {
                foreach (PlayerController player in _party.Players)
                {
                    if (player == null)
                    {
                        continue;
                    }

                    Vector3 at = player.transform.position;
                    if (!_lay.TryGetValue(player, out (int Teleports, Vector3 At) lay) || lay.Teleports != player.TeleportCount)
                    {
                        _lay[player] = lay = (player.TeleportCount, at);
                    }

                    walked = Mathf.Max(walked, new Vector2(at.x - lay.At.x, at.z - lay.At.z).magnitude);
                }
            }

            if (_waking.Tick(deltaTime, walked))
            {
                SetBiomeTrack(MusicState.TrackForScene(gameObject.scene.name), fade: WakingMusic.FadeTime);
            }

            SoundPlayer.SetFog(_waking.Wind);
        }

        /// <summary>Counts who is after the party, or reads off its bar what a boss has left.</summary>
        void Look(float deltaTime)
        {
            _lookIn -= deltaTime;
            if (_lookIn > 0f)
            {
                return;
            }

            _lookIn = LookEvery;
            _foes = 0;
            _bossLeft = 1f;
            if (_state.IsBossFight)
            {
                _bossLeft = BossLeft();
                return;
            }

            foreach (Enemy enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                if (enemy.HasArrived && enemy.IsRoused)
                {
                    Vector3 there = enemy.transform.position;
                    if (PartyFight.Anyone(_party.Players, at => (at - there).sqrMagnitude < NearParty * NearParty))
                    {
                        _foes++;
                    }
                }
            }
        }

        float BossLeft()
        {
            if (_hare != null)
            {
                return _hare.Health.Fraction;
            }

            BossBar bar = FindAnyObjectByType<BossBar>();
            if (bar != null)
            {
                return bar.State.CurrentFraction;
            }

            HoundsBar hounds = FindAnyObjectByType<HoundsBar>();
            return hounds != null ? (hounds.Shown(0) + hounds.Shown(1)) * 0.5f : 1f;
        }

        void PlayLayer()
        {
            if (_layer.Swapped)
            {
                AudioLibrary library = AudioLibrary.Load();
                _tenseSource.Stop();
                _tenseSource.clip = library != null ? library.TenseClip(_layer.Under) : null;
                if (_tenseSource.clip != null)
                {
                    // Runs silently from now on, so that it is there at once when it is needed.
                    _tenseSource.Play();
                }
            }

            if (_layer.Begins && _tenseSource.clip != null && _toSource.clip != null)
            {
                // Both have the same beat, and the layer is a whole part of the piece: the same sample is the same beat.
                _tenseSource.timeSamples = _toSource.timeSamples % _tenseSource.clip.samples;
            }
        }

        void SyncSources(MusicTrack previousTo, bool immediate)
        {
            MusicTrack nextTo = _state.ToTrack;
            if (immediate)
            {
                _fromSource.Stop();
                _fromSource.clip = null;
                StartClip(_toSource, nextTo);
            }
            else if (nextTo != previousTo)
            {
                AudioSource temp = _fromSource;
                _fromSource = _toSource;
                _toSource = temp;
                StartClip(_toSource, nextTo);
            }

            ApplyVolumes();
        }

        void ApplyVolumes()
        {
            float left = SoundPlayer.MusicLeft;
            if (_fromSource != null)
            {
                _fromSource.volume = _state.FromVolume * left;
            }

            if (_toSource != null)
            {
                _toSource.volume = _state.ToVolume * left;
            }

            if (_tenseSource != null)
            {
                _tenseSource.volume = _state.TenseVolume * left;
            }
        }

        void StartClip(AudioSource source, MusicTrack track)
        {
            AudioLibrary library = AudioLibrary.Load();
            AudioClip clip = library != null ? library.MusicClip(track) : null;
            if (clip == null)
            {
                source.Stop();
                source.clip = null;
                return;
            }

            if (source.clip != clip)
            {
                source.clip = clip;
                source.timeSamples = FirstSample(track, clip);
            }

            source.loop = track != MusicTrack.Credits;
            if (!source.isPlaying)
            {
                source.Play();
            }
        }

        /// <summary>Where a piece begins here: at one of its three parts, so that two stages with the same piece don't open alike.</summary>
        int FirstSample(MusicTrack track, AudioClip clip)
        {
            if (track == MusicTrack.Menu || track == MusicTrack.Waking || track == MusicTrack.Credits)
            {
                return 0;
            }

            return clip.samples / Parts * MusicState.PartForScene(gameObject.scene.name, _state.IsBossFight);
        }

        AudioSource CreateMusicSource()
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.volume = 0f;
            return source;
        }
    }
}

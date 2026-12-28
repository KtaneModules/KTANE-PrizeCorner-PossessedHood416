using Events;
using KModkit;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
//using static FakeBombInfo;
using DeafMath = ExMath;
using Rnd = UnityEngine.Random;

public class PrizeCorner : MonoBehaviour {

	public KMBombInfo Bomb;
	public KMAudio Audio;

	static int ModuleIdCounter = 1;
	int ModuleId;	
	private bool ModuleSolved;

	public GameObject[] BabyOBJs;
	private GameObject[] BabyColiders;

	public GameObject LightSource;
	public MeshCollider Mesh;

	public TextMesh TimerText;
	public KMSelectable TimerKMS;

	public GameObject[] WarnSprites;

	public bool DebugMode;
	public GameObject[] DebugCubes;

	private static bool isActive = false;
	private static bool isAni = false;

	private static KMAudio.KMAudioRef BGM = null;

	private class Baby : MonoBehaviour {
 
		private PrizeCorner PrizeCornerScript;

		public int id;

		public GameObject BabyObj;
		public GameObject Head;
		public GameObject Body;
		private GameObject fearCube;
		private GameObject aggroCube;
		private GameObject warn;

		private KMAudio.KMAudioRef scream = null;

		public bool isActive = false;
		public float Aggro;
		public float Fear;
		public bool isFlashed;
		private bool DebugMode = false;
		private float WarnCooldown = 0f;

		private const float MAX_FEAR = 6f;
		private const float MAX_AGGRO = 7f;

		public void Start() {
			BabyObj = this.gameObject;
			Head = this.gameObject.transform.Find("Head").gameObject;
			Body = this.gameObject.transform.Find("Body").gameObject;

			Scatter();
			SetActive(false);
			WipeMemory();
		}

		public void PostSetup(PrizeCorner prizeCorner, int id, bool debug) {
			this.PrizeCornerScript = prizeCorner;
			this.id = id;
			this.DebugMode = debug;

			this.warn = PrizeCornerScript.WarnSprites[id];

			if (DebugMode) {
				fearCube = PrizeCornerScript.DebugCubes[id * 2];
				aggroCube = PrizeCornerScript.DebugCubes[id * 2 + 1];
			}
		}

		public void Update() {
			if(!isActive) return;

			float fearDelta = isFlashed ? 0.1f : -0.03f;
			float aggroDelta = isFlashed ? -0.03f : 0.01f;

			Fear = Mathf.Clamp(Fear + fearDelta, 0.1f, MAX_FEAR);
			Aggro = Mathf.Clamp(Aggro + aggroDelta, 0f, MAX_AGGRO);
			WarnCooldown = Mathf.Clamp(WarnCooldown - Time.deltaTime * Aggro/MAX_AGGRO*4f, 0f, 1f);

			Head.transform.localEulerAngles = new Vector3(0f, Rnd.Range(-10f, +10f) * Fear, 0f);
			Body.transform.localEulerAngles = new Vector3(0f, Rnd.Range(-3f, +3f) * Fear, 0f);

			if(isFlashed && scream == null) {
				scream = PrizeCornerScript.Audio.PlaySoundAtTransformWithRef("PrizeCorner_Scream" + Rnd.Range(1, 4), transform);
			} else if (!isFlashed && scream != null) {
				scream.StopSound();
				scream = null;
			}

			if (Fear >= MAX_FEAR) {
				Scatter();
				Head.transform.localEulerAngles = new Vector3(0f, 0f, 0f);
				Body.transform.localEulerAngles = new Vector3(0f, 0f, 0f);
				PrizeCornerScript.Audio.PlaySoundAtTransform("PrizeCorner_Laugh" + Rnd.Range(1, 10), PrizeCornerScript.transform);
			}

			if (Aggro >= MAX_AGGRO) {
				Scatter();
				Head.transform.localEulerAngles = new Vector3(0f, 0f, 0f);
				Body.transform.localEulerAngles = new Vector3(0f, 0f, 0f);
				PrizeCornerScript.Strike();
				PrizeCornerScript.Audio.PlaySoundAtTransform("PrizeCorner_Laugh" + Rnd.Range(1, 10), PrizeCornerScript.transform);
			} else if (Aggro >= MAX_AGGRO * 0.5f) {
				warn.SetActive(true);
				if (WarnCooldown <= 0f) {
					WarnCooldown = 1f;
					PrizeCornerScript.Audio.PlaySoundAtTransform("PrizeCorner_Warn" + id, PrizeCornerScript.transform);
				}
			} else {
				warn.SetActive(false);
			}

			isFlashed = false;

			if (!DebugMode) return;
			fearCube.transform.localScale = new Vector3(Fear / MAX_FEAR * 0.0185f, 0.003333333f, 0.001f);
			aggroCube.transform.localScale = new Vector3(Aggro / MAX_AGGRO * 0.0185f, 0.003333333f, 0.001f);
		}

		public void Stop() {
			WipeMemory();
			SetActive(false);

			if(scream != null) {
				scream.StopSound();
				scream = null;
			}
		}

		public void SetActive(bool active) {
			isActive = active;
			BabyObj.SetActive(active);
		}

		public void WipeMemory() {
			Aggro = 0f;
			Fear = 0f;
			isFlashed = false;
			warn.SetActive(false);
		}

		public void Scatter() {
			WipeMemory();
			BabyObj.transform.localPosition = new Vector3(Rnd.Range(-39, 40) / 2f, 0f, Rnd.Range(-39, 40) / 2f);
			BabyObj.transform.localEulerAngles = new Vector3(0f, Rnd.Range(0f, 360f), 0f);
		}
	}

	void Awake () { //Avoid doing calculations in here regarding edgework. Just use this for setting up buttons for simplicity.
		ModuleId = ModuleIdCounter++;
		GetComponent<KMBombModule>().OnActivate += Activate;

		TimerKMS.OnInteract += delegate () { TimerPress(); return false; };
	}

	void Activate () { //Shit that should happen when the bomb arrives (factory)/Lights turn on

	}

	void Start () { //Shit that you calculate, usually a majority if not all of the module
		BabyColiders = new GameObject[BabyOBJs.Length];

		foreach (GameObject bb in BabyOBJs) {
			BabyColiders[Array.IndexOf(BabyOBJs, bb)] = bb.transform.Find("Baby_Colider").gameObject;

			bb.AddComponent<Baby>();
			bb.GetComponent<Baby>().PostSetup(this, Array.IndexOf(BabyOBJs, bb), DebugMode);
		}

		isActive = false;
		isAni = false;
		if (BGM != null) {
			BGM.StopSound();
			BGM = null;
		}

		Debug.LogFormat("[Prize Corner #{0}] Running v1.1.", ModuleId);
	}

	void OnDestroy() { //Shit you need to do when the bomb ends
		EnvironmentEvents.OnLightsOn -= OnLightsOn;
		isActive = false;
		isAni = false;
	}

	void Update () { //Shit that happens at any point after initialization
		if(!isActive) return;
		Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

		RaycastHit[] allHit = Physics.RaycastAll(ray);
		foreach (RaycastHit hit in allHit) {
			if ("Baby_Colider" == hit.collider.name && hit.collider.gameObject.transform.IsChildOf(transform)) {
				BabyOBJs[Array.IndexOf(BabyColiders, hit.collider.gameObject)].GetComponent<Baby>().isFlashed = true;
				break;
			}
		}

		RaycastHit mhit;
		Mesh.Raycast(ray, out mhit, 100.0f);
		Vector2 v = mhit.textureCoord;
		if(v == Vector2.zero) return;
		LightSource.transform.localPosition = new Vector3((0.5f - v.x), LightSource.transform.localPosition.y, (0.5f - v.y));

	}

	void Solve () {
		GetComponent<KMBombModule>().HandlePass();
	}

	void Strike () {
		GetComponent<KMBombModule>().HandleStrike();
	}

	void TimerPress() {
		if (isAni || isActive) {
			Debug.LogFormat("[Prize Corner #{0}] Attempting to start, but this or another instance is already active.", ModuleId);
			return;
		}

		Debug.LogFormat("[Prize Corner #{0}] Starting.", ModuleId);
		StartCoroutine(StartupAni());
	}

	private void OnEnable() {
		EnvironmentEvents.OnLightsOn += OnLightsOn;
	}

	private void OnDisable() {
		EnvironmentEvents.OnLightsOn -= OnLightsOn;
	}

	private void OnLightsOn(bool _) {
		if (isActive && !Application.isEditor) {
			SceneManager.Instance.GameplayState.Room.CeilingLight.TurnOff(false);
			Debug.LogFormat("[Prize Corner #{0}] Lights attempted to turn on, turning them off.", ModuleId);
		}
	}

	IEnumerator StartupAni() {
		if(isAni || isActive) yield break;

		isAni = true;
		BGM = Audio.PlaySoundAtTransformWithRef("PrizeCorner_BGM", transform);

		//lights out
		if (!Application.isEditor) {
			SceneManager.Instance.GameplayState.Room.CeilingLight.TurnOff(false);
		}
		yield return new WaitForSeconds(1.62f);
		
		LightSource.SetActive(true);
		yield return new WaitForSeconds(0.68f);

		TimerText.text = "02:00";
		yield return new WaitForSeconds(0.68f);

		isAni = false;
		isActive = true;
		foreach (GameObject bb in BabyOBJs) {
			bb.GetComponent<Baby>().SetActive(true);
		}
		StartCoroutine(Countdown());
	}

	IEnumerator Countdown() {
		int time = DebugMode ? 20 : 120;
		while (time >= 0) {
			TimerText.text = string.Format("{0:00}:{1:00}", time / 60, time % 60);
			yield return new WaitForSeconds(1f);
			time--;
		}

		isAni = true;
		isActive = false;
		Debug.LogFormat("[Prize Corner #{0}] Time's up! Module solved.", ModuleId);

		foreach (GameObject bb in BabyOBJs) {
			bb.GetComponent<Baby>().Stop();
		}

		if (BGM != null) BGM.StopSound();
		Audio.PlaySoundAtTransform("PrizeCorner_Win", transform);
		LightSource.SetActive(false);

		yield return new WaitForSeconds(2.5f);

		if (!Application.isEditor) {
			SceneManager.Instance.GameplayState.Room.CeilingLight.TurnOn(true);
		}
		Solve();
		isAni = false;
	}


/* I have no idea how I would implement this without making it trivial :<
 
#pragma warning disable 414
	private readonly string TwitchHelpMessage = @"Use !{0} to do something.";
#pragma warning restore 414

	IEnumerator ProcessTwitchCommand (string Command) {
		Command = Command.Trim().ToUpperInvariant();
		Solve();
		string[] cmds = Command.Split(' ');

		yield return null;
	}

	IEnumerator TwitchHandleForcedSolve () {
		yield return null;
	}
*/

}

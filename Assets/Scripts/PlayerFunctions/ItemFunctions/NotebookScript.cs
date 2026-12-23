using UnityEngine;

public class NotebookScript : MonoBehaviour
{
	private void Start()
	{
		up = true;
	}
	private void Update()
	{
		if (gc.mode == "endless")
		{
			if (respawnTime > 0f)
			{
				if ((transform.position - player.position).magnitude > 60f)
				{
					respawnTime -= Time.deltaTime;
				}
			}
			else if (!up)
			{
				transform.position = new Vector3(transform.position.x, 4f, transform.position.z);
				up = true;
				audioDevice.Play();
			}
		}
		if (Singleton<InputManager>.Instance.GetActionKey(InputAction.Interact) && Time.timeScale != 0f)
		{
			Ray ray = Camera.main.ScreenPointToRay(new Vector3((float)(Screen.width / 2), (float)(Screen.height / 2), 0f));
			RaycastHit raycastHit;
			if (Physics.Raycast(ray, out raycastHit) && (raycastHit.transform.tag == "Notebook" & Vector3.Distance(player.position, transform.position) < openingDistance))
			{
				if (gc.MathGameOnOff)
				{
                    transform.position = new Vector3(transform.position.x, -20f, transform.position.z);
                    up = false;
                    respawnTime = 120f;
                    gc.CollectNotebook();
                    GameObject gameObject = Instantiate<GameObject>(learningGame);
                    gameObject.GetComponent<MathGameScript>().gc = gc;
                    gameObject.GetComponent<MathGameScript>().baldiScript = bsc;
                    gameObject.GetComponent<MathGameScript>().playerPosition = player.position;
                }
				else
				{
                    base.transform.position = new Vector3(base.transform.position.x, -20f, base.transform.position.z);
                    this.up = false;
                    this.respawnTime = 120f;
					this.gc.CollectNotebook();
                    if (this.gc.player.stamina <= 100f)
                    {
                        this.gc.player.stamina = 100f;
                    }
                    if (this.bsc.baldiWait == 0f)
                    {
                        this.bsc.baldiWait = 3f;
                    }
                    this.bsc.baldiWait = this.bsc.baldiWait / 1.15f;
					gc.NoteBookText();

                }
            }
		}
	}
	public float openingDistance;
	public GameControllerScript gc;
	public BaldiScript bsc;
	public float respawnTime;
	public bool up;
	public Transform player;
	public GameObject learningGame;
	public AudioSource audioDevice;
}

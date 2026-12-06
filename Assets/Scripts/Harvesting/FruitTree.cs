using System.Collections;
using UnityEngine;

public class FruitTree : MonoBehaviour
{
    [SerializeField] private Transform fruits;
    [SerializeField] private float scatterForce = 0.5f;
    private int strikes;
    private bool harvested;

    private void Start()
    {
        if (!fruits)
        {
            Debug.LogError("FruitTree: assign the Fruits container.", this);
            return;
        }

        int count = fruits.childCount;
        int fruitCount = Mathf.Min(Random.Range(3, 6), count);
        int[] order = new int[count];

        for (int i = 0; i < count; i++)
        {
            order[i] = i;
            fruits.GetChild(i).gameObject.SetActive(false);
        }

        for (int i = 0; i < fruitCount; i++)
        {
            int j = Random.Range(i, count);
            int temp = order[i];
            order[i] = order[j];
            order[j] = temp;
            fruits.GetChild(order[i]).gameObject.SetActive(true);
        }
    }

    public void Strike()
    {
        if (harvested || !fruits)
            return;

        strikes++;
        Debug.Log("Fruit tree strikes: " + strikes + "/2", this);

        if (strikes < 2)
            return;

        harvested = true;

        for (int i = fruits.childCount - 1; i >= 0; i--)
        {
            Transform apple = fruits.GetChild(i);
            if (!apple.gameObject.activeSelf)
                continue;

            Rigidbody body = apple.GetComponent<Rigidbody>();
            if (!body)
            {
                Debug.LogWarning("Apple is missing a Rigidbody.", apple);
                continue;
            }

            apple.SetParent(null, true);
            body.isKinematic = false;
            body.useGravity = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            Vector3 direction = apple.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                direction = transform.right;

            body.AddForce(direction.normalized * scatterForce,
                ForceMode.VelocityChange);

            StartCoroutine(EnablePickup(apple.gameObject));
        }
    }

    private IEnumerator EnablePickup(GameObject apple)
    {
        yield return new WaitForSeconds(1f);
        if (apple)
            apple.tag = "food";
    }
}


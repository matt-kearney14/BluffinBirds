using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerEntryUI : MonoBehaviour
{
    public TMP_InputField nameInput;
    public TMP_InputField chipsInput;

    public void SetPlayerNumber(int number)
    {
        nameInput.placeholder.GetComponent<TextMeshProUGUI>().text = "Player " + number;
        chipsInput.text = "1000";
    }

    public PlayerSetup GetSetup()
    {
        return new PlayerSetup
        {
            name = nameInput.text,
            startingChips = int.TryParse(chipsInput.text, out int chips) ? chips : 1000
        };
    }
}
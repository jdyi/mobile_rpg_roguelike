using UnityEngine;
using UnityEngine.SceneManagement;

public class SimpleSceneManager : MonoBehaviour
{
    public static RogueliteClass selectedClass = RogueliteClass.Mage;
    
    public void LoadCharacterSelection()
    {
        SceneManager.LoadScene("MainMenu"); // Reuse MainMenu as character selection
        PlayerPrefs.SetString("GameState", "CharacterSelection");
    }
    
    public void SelectClass(int classIndex)
    {
        selectedClass = (RogueliteClass)classIndex;
        SceneManager.LoadScene("GameScene");
    }
    
    public void LoadGame()
    {
        SceneManager.LoadScene("GameScene");
    }
}
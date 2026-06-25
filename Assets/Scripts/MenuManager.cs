using UnityEngine;

public class MenuManager : MonoBehaviour
{
    // 유니티 화면에서 연결해줄 3개의 하단 패널
    public GameObject moveUI;
    public GameObject analysisUI;
    public GameObject playerUI;

    // Move 버튼을 눌렀을 때 실행될 함수

    private void Start()
    {
        // 🌟 앱이 켜지자마자 Players 탭을 누른 것처럼 강제 실행!
        // (함수 이름은 자네가 탭 버튼에 연결해 둔 실제 함수 이름으로 맞추게나)
        OnClickPlayer(); 
    }
    public void OnClickMove()
    {
        moveUI.SetActive(true);      // 켜기
        analysisUI.SetActive(false); // 끄기
        playerUI.SetActive(false);   // 끄기

        // 다른 패널로 이동 시 FileUI의 ToastPanel을 끄기
        FileManager.Instance.toastGroup.gameObject.SetActive(false);
    }

    // Analysis 버튼을 눌렀을 때 실행될 함수
    public void OnClickAnalysis()
    {
        moveUI.SetActive(false);
        analysisUI.SetActive(true);
        playerUI.SetActive(false);

        // 다른 패널로 이동 시 FileUI의 ToastPanel을 끄기
        FileManager.Instance.toastGroup.gameObject.SetActive(false);
    }

    // Player 버튼을 눌렀을 때 실행될 함수
    public void OnClickPlayer()
    {
        moveUI.SetActive(false);
        analysisUI.SetActive(false);
        playerUI.SetActive(true);
    }
}
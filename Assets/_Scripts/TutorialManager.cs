using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class TutorialManager : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI _tutorialText;
    [SerializeField] PlayerStateMachine _playerStateMachine;

    [SerializeField] IntEventChannelSO _onAnyPlaceBlockSelected;
    [SerializeField] ObjectEventChannelSO _onAnyPuzzleBlockPlaced;
    [SerializeField] ObjectEventChannelSO _onAnyEditingBlockSelected;
    [SerializeField] ObjectEventChannelSO _onAnyEditingBlockRotated;
    [SerializeField] ObjectEventChannelSO _onAnyPuzzleBlockRecalled;
    [SerializeField] ObjectEventChannelSO _onAnyCommandUndone;
    [SerializeField] ObjectEventChannelSO _onAnyCommandRecalled;
    [SerializeField] ObjectEventChannelSO _onAnySparkleColleted;

    private int _tutorialID;
    private bool _hasAnyPlaceBlockSelectedAtThisFrame;
    private bool _hasAnyPuzzleBlockPlacedAtThisFrame;
    private bool _hasAnyEditingBlockSelectedAtThisFrame;
    private bool _hasAnyEditingBlockRotatedAtThisFrame;
    private bool _hasAnyPuzzleBlockRecalledAtThisFrame;
    private bool _hasAnyCommandUndoneAtThisFrame;
    private bool _hasAnyCommandRecalledAtThisFrame;
    private bool _hasAnySparkleColletedAtThiFrame;

    private void OnEnable()
    {
        _onAnyPlaceBlockSelected.OnEventRaised += HandleOnAnyPlaceBlockSelected;
        _onAnyPuzzleBlockPlaced.OnEventRaised += HandleOnAnyPuzzleBlockPlaced;
        _onAnyEditingBlockSelected.OnEventRaised += HandleOnAnyEditingBlockSelected;
        _onAnyEditingBlockRotated.OnEventRaised += HandleOnAnyPuzzleBlockRotated;
        _onAnyPuzzleBlockRecalled.OnEventRaised += HandleOnAnyPuzzleBlockRecalled;
        _onAnyCommandUndone.OnEventRaised += HandleOnAnyCommandUndone;
        _onAnyCommandRecalled.OnEventRaised += HandleOnAnyCommandRecalled;
        _onAnySparkleColleted.OnEventRaised += HandleOnAnySparkleColleted;
    }

    private void OnDisable()
    {
        _onAnyPlaceBlockSelected.OnEventRaised -= HandleOnAnyPlaceBlockSelected;
        _onAnyPuzzleBlockPlaced.OnEventRaised -= HandleOnAnyPuzzleBlockPlaced;
        _onAnyEditingBlockSelected.OnEventRaised -= HandleOnAnyEditingBlockSelected;
        _onAnyEditingBlockRotated.OnEventRaised -= HandleOnAnyPuzzleBlockRotated;
        _onAnyPuzzleBlockRecalled.OnEventRaised -= HandleOnAnyPuzzleBlockRecalled;
        _onAnyCommandUndone.OnEventRaised -= HandleOnAnyCommandUndone;
        _onAnyCommandRecalled.OnEventRaised -= HandleOnAnyCommandRecalled;
        _onAnySparkleColleted.OnEventRaised -= HandleOnAnySparkleColleted;
    }
    private void Start()
    {
        _tutorialText.text = "Nhấn giữ con lăn giữa và di chuyển chuột để xoay Camera.";
    }
    // Update is called once per frame
    void Update()
    {
        switch (_tutorialID)
        {
            case 0:
                {
                    if (Mouse.current.middleButton.isPressed && Mouse.current.delta.ReadValue() != Vector2.zero)
                    {
                        _tutorialID++;
                        _tutorialText.text = "Lăn lên/xuống để phóng to/thu nhỏ Camera.";
                    }
                    break;
                }
            case 1:
                {
                    if (Mouse.current.scroll.ReadValue().y != 0)
                    {
                        _tutorialID++;
                        _tutorialText.text = "Chọn khối bất kỳ trong danh sách khối phía dưới để chuẩn bị đặt.";
                    }
                    break;
                }
            case 2:
                {
                    if (_hasAnyPlaceBlockSelectedAtThisFrame)
                    {
                        _hasAnyPlaceBlockSelectedAtThisFrame = false;
                        _tutorialID++;
                        _tutorialText.text = "Chọn hình dấu cộng ứng với vị trí mong muốn để đặt khối vào đó. Chỉ có thể đặt khối bên cạnh khối bắt đầu hoặc có liên kết với khối bắt đầu. Có thể đổi khối khác để đặt lại trong danh sách.";
                    }
                    break;
                }
            case 3:
                {
                    if (_hasAnyPuzzleBlockPlacedAtThisFrame)
                    {
                        _hasAnyPuzzleBlockPlacedAtThisFrame = false;
                        _tutorialID++;
                        _tutorialText.text = "Chọn khối bất kỳ để bắt đầu tùy chỉnh khối (kể cả khối bắt đầu).";
                    }
                    break;
                }
            case 4:
                {
                    if (_hasAnyEditingBlockSelectedAtThisFrame)
                    {
                        _hasAnyEditingBlockSelectedAtThisFrame = false;
                        _tutorialID++;
                        _tutorialText.text = "Dùng W/S để khối đang được tùy chỉnh xoay lên/xuống hoặc dùng A/D để khối đang được tùy chỉnh xoay sang trái/phải.";
                    }
                    break;
                }
            case 5:
                {
                    if (_hasAnyEditingBlockRotatedAtThisFrame)
                    {
                        _hasAnyEditingBlockRotatedAtThisFrame = false;
                        _tutorialID++;
                        _tutorialText.text = "Dùng Backspace để thu hồi khối đang được tùy chỉnh. Lưu ý: không thể thu hồi khối bắt đầu và thu hồi một khối có thể thu hồi khối bị mất liên kết với khối bắt đầu";
                    }
                    break;
                }
            case 6:
                {
                    if (_hasAnyPuzzleBlockRecalledAtThisFrame)
                    {
                        _hasAnyPuzzleBlockRecalledAtThisFrame = false;
                        _tutorialID++;
                        _tutorialText.text = "Có thể dùng mũi tên sang trái để quay lại bước trước đó.";
                    }
                    break;
                }
            case 7:
                {
                    if (_hasAnyCommandUndoneAtThisFrame)
                    {
                        _hasAnyCommandUndoneAtThisFrame = false;
                        _tutorialID++;
                        _tutorialText.text = "Có thể dùng mũi tên sang phải để trở lại bước sau.";
                    }
                    break;
                }
            case 8:
                {
                    if (_hasAnyCommandRecalledAtThisFrame)
                    {
                        _hasAnyCommandRecalledAtThisFrame = false;
                        _tutorialID++;
                        _tutorialText.text = "Bây giờ hãy đặt các khối vào vị trí của các Dấu sáng để thu thập Dấu sáng.";
                    }
                    break;
                }
            case 9:
                {
                    if (_hasAnySparkleColletedAtThiFrame)
                    {
                        _hasAnySparkleColletedAtThiFrame = false;
                        _tutorialID++;
                        _tutorialText.text = "Chúc mừng!!! Bây giờ hãy cố gắng hoàn thành hình yêu cầu được chiếu trên tường để qua màn.";
                    }
                    break;
                }
        }

        _hasAnyPlaceBlockSelectedAtThisFrame = false;
        _hasAnyPuzzleBlockPlacedAtThisFrame = false;
        _hasAnyEditingBlockSelectedAtThisFrame = false;
        _hasAnyEditingBlockRotatedAtThisFrame = false;
        _hasAnyPuzzleBlockRecalledAtThisFrame = false;
        _hasAnyCommandUndoneAtThisFrame = false;
        _hasAnyCommandRecalledAtThisFrame = false;
        _hasAnySparkleColletedAtThiFrame = false;
    }

    private void HandleOnAnyPlaceBlockSelected(int block)
    {
        _hasAnyPlaceBlockSelectedAtThisFrame = true;
    }
    private void HandleOnAnyPuzzleBlockPlaced(object block)
    {
        if ((block as PuzzleBlockController) != null)
        {
            _hasAnyPuzzleBlockPlacedAtThisFrame = true;
        }
    }
    private void HandleOnAnyEditingBlockSelected(object block)
    {
        if((block as PuzzleBlockController) != null)
        {
            _hasAnyEditingBlockSelectedAtThisFrame = true;
        }
    }
    private void HandleOnAnyPuzzleBlockRotated(object block)
    {
        if ((block as PuzzleBlockController) != null)
        {
            _hasAnyEditingBlockRotatedAtThisFrame = true;
        }
    }
    private void HandleOnAnyPuzzleBlockRecalled(object block)
    {
        if ((block as PuzzleBlockController) != null)
        {
            _hasAnyPuzzleBlockRecalledAtThisFrame = true;
        }
    }
    private void HandleOnAnyCommandUndone(object command)
    {
        if(command is Command)
        {
            _hasAnyCommandUndoneAtThisFrame = true;
        }
    }
    private void HandleOnAnyCommandRecalled(object command)
    {
        if (command is Command)
        {
            _hasAnyCommandRecalledAtThisFrame = true;
        }
    }
    private void HandleOnAnySparkleColleted(object sparkle)
    {
        if(sparkle is SparkleController)
        {
            _hasAnySparkleColletedAtThiFrame = true;
        }
    }
}

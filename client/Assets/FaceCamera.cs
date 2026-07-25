using UnityEngine;

public class FaceCamera : MonoBehaviour
{
    private Camera mainCam;

    void Start()
    {
        // 缓存主摄像机，避免每帧去查找，提升性能
        mainCam = Camera.main; 
    }

    // 使用 LateUpdate 而不是 Update
    // 确保在摄像机移动/场景物体旋转完毕后，最后再调整文字的朝向
    void LateUpdate()
    {
        if (mainCam != null)
        {
            // 直接让文字的旋转值等于摄像机的旋转值
            transform.rotation = mainCam.transform.rotation;
        }
    }
}
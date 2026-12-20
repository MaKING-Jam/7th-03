using System;
using UnityEditor;

// 한글 폰트(SDF)는 Play할 때마다 새 글자가 추가돼서, 고친 것이 없어도 깃 변경 목록에 뜸
// 글자는 게임에서 그때그때 만들어지므로 저장하지 않게 막음
// 폰트 설정을 일부러 바꿔서 저장해야 할 때는 이 파일을 잠깐 빼고 저장
public class KeepFontAssets : AssetModificationProcessor
{
    private static string[] OnWillSaveAssets(string[] paths)
    {
        return Array.FindAll(paths, path => !(path.EndsWith(" SDF.asset") &&
            (path.StartsWith("Assets/Fonts/") || path.StartsWith("Assets/Resources/Fonts/"))));
    }
}

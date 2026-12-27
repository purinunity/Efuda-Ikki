using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

public partial class ShowdownCutInPopup
{
    // 「特殊札発動」の画像。UIImages テーブルの "special" から選択中の言語の絵を表示する
    private readonly LocalizedSprite localizedSpecialActivation =
        new LocalizedSprite { TableReference = "UIImages", TableEntryReference = "special" };

    public IEnumerator Play(Data data)
    {
        Initialize();
        gameObject.SetActive(true);
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.interactable = true;
        closeRequested = false;
        cancelled = false;

        ShowBaseResult(data);
        if (data != null)
        {
            PlayRoleEffects(data.PlayerBaseRoleRank, data.CpuBaseRoleRank);
        }
        yield return AnimateRoleFrameIn();
        yield return WaitForAdvanceInput();
        if (cancelled) yield break;

        if (HasEffectSteps(data))
        {
            yield return ShowSpecialCall();
            yield return WaitForAdvanceInput();
            if (cancelled) yield break;

            foreach (Data.EffectStepData step in data.EffectSteps)
            {
                yield return ShowEffectStep(step);
                yield return WaitForAdvanceInput();
                if (cancelled) yield break;
            }
        }

        yield return ShowFinalResult(data);
        if (cancelled) yield break;
        if (data != null && data.IsMatchDecided)
        {
            // Keep the decisive final cut-in on screen until the player gives
            // one new input. The match-result panel is shown only after this
            // coroutine returns, so it cannot replace the cut-in automatically.
            ConfigureCloseButtonVisual(true);
            closeButton.gameObject.SetActive(true);
            closeButton.Select();
            yield return WaitForAdvanceInput();
            HideImmediately();
            yield break;
        }

        yield return new WaitUntil(() => closeRequested);

        HideImmediately();
    }

    private static bool HasEffectSteps(Data data)
    {
        return data != null && data.EffectSteps != null && data.EffectSteps.Count > 0;
    }

    private IEnumerator WaitForAdvanceInput()
    {
        yield return null;

        while (!cancelled && (Input.GetMouseButton(0) || Input.touchCount > 0))
        {
            yield return null;
        }

        while (!cancelled && !IsAdvanceInputDown())
        {
            yield return null;
        }
    }

    private static bool IsAdvanceInputDown()
    {
        // 簡易オプション(Esc)を操作しているクリックで、演出が進まないようにする
        if (EscOptionPanel.IsBlockingInput) return false;

        if (Input.GetMouseButtonDown(0) ||
            Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            return true;
        }

        if (Input.touchCount <= 0)
        {
            return false;
        }

        Touch touch = Input.GetTouch(0);
        return touch.phase == TouchPhase.Began;
    }
    private void ShowBaseResult(Data data)
    {
        SetBackground(assetSet != null ? assetSet.cutInBackground : null, new Color(0.82f, 0.82f, 0.82f, 1f));
        SetCharacters(data);
        SetCardImages(playerCardImages, data.PlayerCardSprites, data.PlayerCardHighlights);
        SetCardImages(cpuCardImages, data.CpuCardSprites, data.CpuCardHighlights);
        SetImage(playerSpecialCardImage, data.PlayerSpecialCardSprite);
        SetImage(cpuSpecialCardImage, data.CpuSpecialCardSprite);
        playerSpecialCardTooltip.SetCardData(data.PlayerSpecialCardData);
        cpuSpecialCardTooltip.SetCardData(data.CpuSpecialCardData);
        ResetSpecialCardHighlights();
        SetRole(playerRoleImage, null, true, data.PlayerBaseRoleName, data.PlayerBaseRoleRank);
        SetRole(cpuRoleImage, null, false, data.CpuBaseRoleName, data.CpuBaseRoleRank);
        SetScoresImmediately(data.PlayerBaseScore, data.CpuBaseScore);
        SetActive(specialActivationImage, false);
        SetActive(specialCallBackdropImage, false);
        SetActive(resultBackdropImage, false);
        SetActive(resultStampImage, false);
        SetActive(cpuResultStampImage, false);
        specialCallText.gameObject.SetActive(false);
        resultText.gameObject.SetActive(false);
        damageText.gameObject.SetActive(false);
        SetLifeDeductionActive(playerLifeDeductionText, false);
        SetLifeDeductionActive(cpuLifeDeductionText, false);
        closeButton.gameObject.SetActive(false);
    }

    private IEnumerator ShowSpecialCall()
    {
        Sprite activationSprite = assetSet != null ? assetSet.specialActivation : null;
        SetImage(specialActivationImage, activationSprite);
        SetActive(specialCallBackdropImage, false);
        SetActive(resultBackdropImage, false);
        SetActive(resultStampImage, false);
        SetActive(cpuResultStampImage, false);
        ResetSpecialCardHighlights();
        specialCallText.gameObject.SetActive(false);
        resultText.gameObject.SetActive(false);
        damageText.gameObject.SetActive(false);
        SetLifeDeductionActive(playerLifeDeductionText, false);
        SetLifeDeductionActive(cpuLifeDeductionText, false);
        closeButton.gameObject.SetActive(false);

        if (specialActivationImage == null || activationSprite == null)
        {
            yield break;
        }

        // 翻訳画像が見つからない場合は assetSet.specialActivation(元の絵)がそのまま表示される
        LocalizeSprite.Present(specialActivationImage, localizedSpecialActivation);

        Color visibleColor = Color.white;
        specialActivationImage.color = new Color(
            visibleColor.r,
            visibleColor.g,
            visibleColor.b,
            0f);

        if (specialActivationFadeDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < specialActivationFadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.Clamp01(elapsed / specialActivationFadeDuration));
                specialActivationImage.color = new Color(
                    visibleColor.r,
                    visibleColor.g,
                    visibleColor.b,
                    alpha);
                yield return null;
            }
        }

        specialActivationImage.color = visibleColor;
    }

    private IEnumerator ShowEffectStep(Data.EffectStepData step)
    {
        if (step == null)
        {
            yield break;
        }

        SetRole(playerRoleImage, null, true, step.PlayerRoleName, step.PlayerRoleRank);
        SetRole(cpuRoleImage, null, false, step.CpuRoleName, step.CpuRoleRank);
        HighlightSpecialCard(step.OwnerPlayerId);

        SetActive(specialActivationImage, false);
        specialCallText.text = GetSpecialCallText(step.OwnerPlayerId, step.EffectName);
        SetActive(specialCallBackdropImage, true);
        SetActive(resultBackdropImage, false);
        SetActive(resultStampImage, false);
        SetActive(cpuResultStampImage, false);
        specialCallText.gameObject.SetActive(true);
        resultText.gameObject.SetActive(false);
        damageText.gameObject.SetActive(false);
        SetLifeDeductionActive(playerLifeDeductionText, false);
        SetLifeDeductionActive(cpuLifeDeductionText, false);
        closeButton.gameObject.SetActive(false);
        yield return AnimateScoresTo(step.PlayerScore, step.CpuScore);
    }

    private IEnumerator ShowFinalResult(Data data)
    {
        SetBackground(assetSet != null ? assetSet.cutInBackground : null, Color.black);
        SetRole(playerRoleImage, null, true, data.PlayerFinalRoleName, data.PlayerFinalRoleRank);
        SetRole(cpuRoleImage, null, false, data.CpuFinalRoleName, data.CpuFinalRoleRank);
        ResetSpecialCardHighlights();
        SetActive(specialActivationImage, false);
        SetActive(specialCallBackdropImage, false);
        SetActive(resultBackdropImage, false);
        SetResultStamp(resultStampImage, GetPlayerResultStampSprite(data), data, 0);
        SetResultStamp(cpuResultStampImage, GetCpuResultStampSprite(data), data, 1);
        specialCallText.gameObject.SetActive(false);
        resultText.gameObject.SetActive(false);
        damageText.gameObject.SetActive(false);
        SetLifeDeductionActive(playerLifeDeductionText, false);
        SetLifeDeductionActive(cpuLifeDeductionText, false);
        closeButton.gameObject.SetActive(false);
        yield return AnimateScoresTo(data.PlayerFinalScore, data.CpuFinalScore);
        if (cancelled) yield break;
        yield return ShowLifeDeduction(data);
        if (cancelled || data.IsMatchDecided)
        {
            yield break;
        }

        ConfigureCloseButtonVisual(false);
        closeButton.gameObject.SetActive(true);
        closeButton.Select();
    }

    private IEnumerator AnimateRoleFrameIn()
    {
        RectTransform cpuRect = GetActiveRect(cpuRoleImage);
        RectTransform playerRect = GetActiveRect(playerRoleImage);
        if (cpuRect == null && playerRect == null)
        {
            yield break;
        }

        Vector2 cpuEnd = cpuRect != null ? cpuRect.anchoredPosition : Vector2.zero;
        Vector2 playerEnd = playerRect != null ? playerRect.anchoredPosition : Vector2.zero;
        float slideDistance = GetStageSlideDistance();
        Vector2 cpuStart = cpuEnd + Vector2.right * slideDistance;
        Vector2 playerStart = playerEnd + Vector2.left * slideDistance;

        if (roleFrameInDuration <= 0f)
        {
            SetAnchoredPosition(cpuRect, cpuEnd);
            SetAnchoredPosition(playerRect, playerEnd);
            yield break;
        }

        SetAnchoredPosition(cpuRect, cpuStart);
        SetAnchoredPosition(playerRect, playerStart);

        float elapsed = 0f;
        while (elapsed < roleFrameInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / roleFrameInDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            SetAnchoredPosition(cpuRect, Vector2.LerpUnclamped(cpuStart, cpuEnd, t));
            SetAnchoredPosition(playerRect, Vector2.LerpUnclamped(playerStart, playerEnd, t));
            yield return null;
        }

        SetAnchoredPosition(cpuRect, cpuEnd);
        SetAnchoredPosition(playerRect, playerEnd);
    }

    private float GetStageSlideDistance()
    {
        if (stage != null && stage.rect.width > 0f)
        {
            return stage.rect.width;
        }

        return 1024f;
    }

    private void SetScoresImmediately(int playerScore, int cpuScore)
    {
        currentPlayerScore = playerScore;
        currentCpuScore = cpuScore;
        SetScoreText(playerScoreText, currentPlayerScore);
        SetScoreText(cpuScoreText, currentCpuScore);
    }

    private IEnumerator AnimateScoresTo(int targetPlayerScore, int targetCpuScore)
    {
        if (currentPlayerScore == targetPlayerScore && currentCpuScore == targetCpuScore)
        {
            yield break;
        }

        WaitForSecondsRealtime wait = scoreStepInterval > 0f
            ? new WaitForSecondsRealtime(scoreStepInterval)
            : null;

        while (!cancelled && (currentPlayerScore != targetPlayerScore || currentCpuScore != targetCpuScore))
        {
            currentPlayerScore = MoveScoreOneStep(currentPlayerScore, targetPlayerScore);
            currentCpuScore = MoveScoreOneStep(currentCpuScore, targetCpuScore);
            SetScoreText(playerScoreText, currentPlayerScore);
            SetScoreText(cpuScoreText, currentCpuScore);

            if (wait != null)
            {
                yield return wait;
            }
            else
            {
                yield return null;
            }
        }
    }

    private static int MoveScoreOneStep(int current, int target)
    {
        if (current < target)
        {
            return current + 1;
        }

        if (current > target)
        {
            return current - 1;
        }

        return current;
    }

    private static void SetScoreText(TextMeshProUGUI text, int score)
    {
        if (text != null)
        {
            //text.text = $"{score}点";
            text.text = $"{score}";
        }
    }

    private IEnumerator ShowLifeDeduction(Data data)
    {
        if (data == null || data.IsDraw || data.Damage <= 0)
        {
            yield break;
        }

        TextMeshProUGUI deductionText =
            data.WinnerIndex == 0 ? cpuLifeDeductionText : playerLifeDeductionText;
        if (deductionText == null)
        {
            yield break;
        }

        deductionText.text = $"-{data.Damage}";
        SetLifeDeductionActive(deductionText, true);

        RectTransform deductionRect = deductionText.rectTransform;
        Vector3 startScale = Vector3.one * 0.72f;
        Color visibleColor = deductionText.color;
        SetLocalScale(deductionRect, startScale);
        SetAlpha(deductionText, 0f);

        if (lifeDeductionInDuration > 0f)
        {
            float elapsed = 0f;
            while (elapsed < lifeDeductionInDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.Clamp01(elapsed / lifeDeductionInDuration));
                SetLocalScale(
                    deductionRect,
                    Vector3.LerpUnclamped(startScale, Vector3.one, t));
                SetAlpha(deductionText, visibleColor.a * t);
                yield return null;
            }
        }

        SetLocalScale(deductionRect, Vector3.one);
        deductionText.color = visibleColor;
    }

    // 「プレイヤーの封札」のような文章を、選択中の言語で作る。
    // 札の名前は、日本語名(SpecialCardCatalog の DisplayName)を UI テーブルのキーとして翻訳する。
    // 訳文が見つからない場合は日本語のまま表示する。
    private static string GetSpecialCallText(int ownerPlayerId, string effectName)
    {
        bool isPlayer = ownerPlayerId == 0;
        string fallback = (isPlayer ? "プレイヤー" : "CPU") + "の" + effectName;
        if (!LocalizationSettings.InitializationOperation.IsDone) return fallback;

        StringTable table = LocalizationSettings.StringDatabase.GetTable("UI");
        StringTableEntry sentence = table != null
            ? table.GetEntry(isPlayer ? "special_call_player" : "special_call_cpu")
            : null;
        StringTableEntry cardName = table != null && !string.IsNullOrEmpty(effectName)
            ? table.GetEntry(effectName)
            : null;
        if (sentence == null || string.IsNullOrEmpty(sentence.LocalizedValue) ||
            cardName == null || string.IsNullOrEmpty(cardName.LocalizedValue))
        {
            return fallback;
        }

        return sentence.GetLocalizedString(cardName.LocalizedValue);
    }

    // 勝敗のスタンプを、選択中の言語の画像(UIImages テーブルの "勝"・"負"・"分")で表示する。
    // 翻訳画像が見つからない場合は sprite(元の絵)がそのまま表示される。
    private void SetResultStamp(Image image, Sprite sprite, Data data, int playerIndex)
    {
        SetImage(image, sprite);
        if (image == null || sprite == null) return;

        string key = data.IsDraw ? "分" : data.WinnerIndex == playerIndex ? "勝" : "負";
        LocalizeSprite.Present(
            image,
            new LocalizedSprite { TableReference = "UIImages", TableEntryReference = key });
    }

    private Sprite GetPlayerResultStampSprite(Data data)
    {
        if (assetSet == null || data == null)
        {
            return null;
        }

        if (data.IsDraw)
        {
            return assetSet.drawResult;
        }

        return data.WinnerIndex == 0 ? assetSet.winResult : assetSet.loseResult;
    }

    private Sprite GetCpuResultStampSprite(Data data)
    {
        if (assetSet == null || data == null)
        {
            return null;
        }

        if (data.IsDraw)
        {
            return assetSet.drawResult;
        }

        return data.WinnerIndex == 1 ? assetSet.winResult : assetSet.loseResult;
    }

}

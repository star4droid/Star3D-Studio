using Star3D.Events;
using Star3D.UI;
using System;
using TMPro;

namespace Star3D.Localization.Components;

[DisallowMultipleComponent]
public class LocalizeAudioClipEvent : MonoBehaviour
{
    [Serializable]
    public class AudioEvent : UnityEvent<AudioClip>
    {
    }

    [SerializeField]
    private LocalizedAudioClip assetReference = new LocalizedAudioClip();

    [SerializeField]
    private AudioEvent onUpdateAsset = new AudioEvent();

    public LocalizedAudioClip AssetReference => assetReference;

    private void OnEnable()
    {
        assetReference.AssetChanged += Set;
    }

    private void OnDisable()
    {
        assetReference.AssetChanged -= Set;
    }

    private void Set(AudioClip c)
    {
        AudioSource component = GetComponent<AudioSource>();
        if ((object)component != null)
        {
            bool isPlaying = component.isPlaying;
            component.clip = c;
            if (isPlaying || (component.playOnAwake && isActiveAndEnabled))
            {
                component.Play();
            }
        }
        onUpdateAsset.Invoke(c);
    }
}

[DisallowMultipleComponent]
public class LocalizeStringEvent : MonoBehaviour
{
    [Serializable]
    public class StringEvent : UnityEvent<string>
    {
    }

    [SerializeField]
    private LocalizedString stringReference = new LocalizedString();

    [SerializeField]
    [Tooltip("Also puts the words in the text of this object")]
    private bool setText = true;

    [SerializeField]
    private StringEvent onUpdateString = new StringEvent();

    public LocalizedString StringReference
    {
        get
        {
            return stringReference;
        }
        set
        {
            bool flag = isActiveAndEnabled;
            if (flag)
            {
                OnDisable();
            }
            stringReference = value;
            if (flag)
            {
                OnEnable();
            }
        }
    }

    public StringEvent OnUpdateString
    {
        get
        {
            return onUpdateString;
        }
        set
        {
            onUpdateString = value;
        }
    }

    private void OnEnable()
    {
        stringReference.StringChanged += Set;
    }

    private void OnDisable()
    {
        stringReference.StringChanged -= Set;
    }

    public void RefreshString()
    {
        stringReference.RefreshString();
    }

    public void SetEntry(string k)
    {
        stringReference.TableEntryReference = k;
    }

    public void SetTable(string t)
    {
        stringReference.TableReference = t;
        stringReference.RefreshString();
    }

    private void Set(string s)
    {
        if (setText)
        {
            TMP_Text component = GetComponent<TMP_Text>();
            if ((object)component != null)
            {
                component.text = s;
            }
            else
            {
                Text component2 = GetComponent<Text>();
                if ((object)component2 != null)
                {
                    component2.text = s;
                }
            }
        }
        onUpdateString.Invoke(s);
    }
}

[DisallowMultipleComponent]
public class LocalizeSpriteEvent : MonoBehaviour
{
    [Serializable]
    public class SpriteEvent : UnityEvent<Sprite>
    {
    }

    [SerializeField]
    private LocalizedSprite assetReference = new LocalizedSprite();

    [SerializeField]
    private SpriteEvent onUpdateAsset = new SpriteEvent();

    public LocalizedSprite AssetReference => assetReference;

    public SpriteEvent OnUpdateAsset => onUpdateAsset;

    private void OnEnable()
    {
        assetReference.AssetChanged += Set;
    }

    private void OnDisable()
    {
        assetReference.AssetChanged -= Set;
    }

    private void Set(Sprite s)
    {
        Image component = GetComponent<Image>();
        if ((object)component != null)
        {
            component.sprite = s;
        }
        else
        {
            SpriteRenderer component2 = GetComponent<SpriteRenderer>();
            if ((object)component2 != null)
            {
                component2.sprite = s;
            }
        }
        onUpdateAsset.Invoke(s);
    }
}

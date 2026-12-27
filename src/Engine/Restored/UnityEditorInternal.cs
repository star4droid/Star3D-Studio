using Star3D;
using System;
using System.Collections;
using UnityEditor;

namespace UnityEditorInternal;

public class ReorderableList
{
    public delegate void ElementCallbackDelegate(Rect r, int i, bool active, bool focused);

    public delegate void HeaderCallbackDelegate(Rect r);

    public delegate float ElementHeightCallbackDelegate(int i);

    public delegate void AddCallbackDelegate(ReorderableList l);

    public delegate void ReorderCallbackDelegate(ReorderableList l);

    public ElementCallbackDelegate drawElementCallback;

    public HeaderCallbackDelegate drawHeaderCallback;

    public ElementHeightCallbackDelegate elementHeightCallback;

    public AddCallbackDelegate onAddCallback;

    public AddCallbackDelegate onRemoveCallback;

    public AddCallbackDelegate onSelectCallback;

    public AddCallbackDelegate onChangedCallback;

    public ReorderCallbackDelegate onReorderCallback;

    public float elementHeight = 21f;

    public float headerHeight = 20f;

    public float footerHeight = 20f;

    private readonly bool drag;

    private readonly bool head;

    private readonly bool add;

    private readonly bool del;

    private readonly Type et;

    public int index { get; set; } = -1;

    public SerializedProperty serializedProperty { get; set; }

    public IList list { get; set; }

    public int count => serializedProperty?.arraySize ?? list?.Count ?? 0;

    public ReorderableList(SerializedObject o, SerializedProperty p, bool draggable = true, bool displayHeader = true, bool displayAddButton = true, bool displayRemoveButton = true)
    {
        serializedProperty = p;
        drag = draggable;
        head = displayHeader;
        add = displayAddButton;
        del = displayRemoveButton;
    }

    public ReorderableList(IList l, Type t, bool draggable = true, bool displayHeader = true, bool displayAddButton = true, bool displayRemoveButton = true)
    {
        list = l;
        et = t;
        drag = draggable;
        head = displayHeader;
        add = displayAddButton;
        del = displayRemoveButton;
    }

    public void DoLayoutList()
    {
        EditorGUILayout.BeginVertical("box");
        if (head)
        {
            if (drawHeaderCallback != null)
            {
                drawHeaderCallback(new Rect(0f, -100f, 320f, 18f));
            }
            else
            {
                EditorGUILayout.LabelField(serializedProperty?.displayName ?? "List", EditorStyles.boldLabel);
            }
        }
        Action action = null;
        for (int i = 0; i < count; i++)
        {
            int k = i;
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            float h = elementHeightCallback?.Invoke(i) ?? elementHeight;
            if (drawElementCallback != null)
            {
                drawElementCallback(new Rect(0f, i * 1000, 320f, h), i, index == i, focused: false);
            }
            else if (serializedProperty != null)
            {
                EditorGUILayout.PropertyField(serializedProperty.GetArrayElementAtIndex(i), true);
            }
            else
            {
                EditorGUILayout.LabelField(list[i]?.ToString() ?? "");
            }
            GUILayout.EndVertical();
            if (GUILayout.Button("⋮", GUILayout.Width(32f)))
            {
                index = k;
                GenericMenu genericMenu = new GenericMenu();
                if (drag && k > 0)
                {
                    genericMenu.AddItem(new GUIContent("Move up"), on: false, () =>
                    {
                        Move(k, k - 1);
                    });
                }
                if (drag && k < count - 1)
                {
                    genericMenu.AddItem(new GUIContent("Move down"), on: false, () =>
                    {
                        Move(k, k + 1);
                    });
                }
                if (del)
                {
                    genericMenu.AddItem(new GUIContent("Remove"), on: false, () =>
                    {
                        index = k;
                        if (onRemoveCallback != null)
                        {
                            onRemoveCallback(this);
                        }
                        else if (serializedProperty != null)
                        {
                            serializedProperty.DeleteArrayElementAtIndex(k);
                        }
                        else
                        {
                            list.RemoveAt(k);
                        }
                        Done();
                    });
                }
                onSelectCallback?.Invoke(this);
                genericMenu.ShowAsContext();
            }
            GUILayout.EndHorizontal();
        }
        action?.Invoke();
        if (add && GUILayout.Button("+"))
        {
            index = count;
            if (onAddCallback != null)
            {
                onAddCallback(this);
            }
            else if (serializedProperty != null)
            {
                serializedProperty.arraySize++;
            }
            else
            {
                list.Add((et.IsValueType || et.GetConstructor(Type.EmptyTypes) != null) ? Activator.CreateInstance(et) : null);
            }
            Done();
        }
        EditorGUILayout.EndVertical();
    }

    private void Move(int a, int b)
    {
        if (serializedProperty != null)
        {
            serializedProperty.MoveArrayElement(a, b);
        }
        else
        {
            object value = list[a];
            list.RemoveAt(a);
            list.Insert(b, value);
        }
        index = b;
        onReorderCallback?.Invoke(this);
        Done();
    }

    private void Done()
    {
        serializedProperty?.serializedObject.ApplyModifiedProperties();
        onChangedCallback?.Invoke(this);
        EditorHost.repaint?.Invoke();
    }

    public void DoList(Rect r)
    {
        DoLayoutList();
    }

    public float GetHeight()
    {
        return (float)count * elementHeight + headerHeight + footerHeight;
    }
}

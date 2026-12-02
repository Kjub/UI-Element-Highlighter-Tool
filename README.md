# UI Element Highlighter Tool

The **UI Element Highlighter Tool** is an Unity Editor extension designed to improve the workflow for developers and designers working with Unity's UI system. This tool offers an intuitive interface within the Unity Editor, allowing users to easily navigate, identify, and interact with `RectTransform` components in the Scene View.

![UIElementHighlighterShowVideo](https://github.com/Kjub/UI-Element-Highlighter-Tool/assets/7487311/df0ca984-105d-48df-852b-fe5698e6caee)


## Features

-   **Interactive UI Element List**: Displays a hierarchical list of all UI elements within the Scene or Prefab Editor, providing a clear overview of the UI structure. This feature simplifies navigation through complex UI hierarchies.
-   **Scene View Highlighting**: Highlights the corresponding UI element in the Scene View when hovered over in the list. The highlight colors for both fill and outline are customizable.
-   **Customizable Highlight Colors**: Users can personalize the fill and outline colors of the highlight through a settings window, tailoring the appearance to fit their preferences or project themes.
-   **Layer and Tag Ignoring**: Offers the capability to specify layers and tags to ignore. This prevents certain UI elements from appearing in the list and being highlighted, streamlining the UI selection process.
-   **Seamless Integration**: Designed to integrate smoothly within Unity's existing UI and Editor workflow, enhancing productivity without disrupting the familiar development environment.

## Installation

To install the **UI Element Highlighter Tool**, add the package to your Unity project via the Unity Package Manager (UPM) using the Git URL:

1. Open your Unity project and navigate to **Window > Package Manager**.
2. Click the **+** button in the top-left corner and select **Add package from git URL...**.
3. Enter the Git URL: `https://github.com/Kjub/UI-Element-Highlighter-Tool.git` and click 'Add'.
4. The package will now be installed and ready for use within your project.

## Usage

The **UI Element Highlighter Tool** can be easily accessed in two ways:

-   **Through the Unity Editor Toolbar**: Navigate to **Tools > UI Element Selector** to open the UI Element Selector window.
-   **Directly in the Scene/Prefab View**: Simply use keybind (default "H") on any UI element within the Scene or Prefab view to activate the highlighter tool and interact with the selected element. If you are using Unity6 and higher, you can also right-click and pick "UI Highlight" option from context menu.
-   **In the Game View during Play mode**: Hover a UI element in the running game and press the same keybind. The Game view must have keyboard focus, and the project must use the legacy Input Manager (Active Input Handling set to "Input Manager (Old)" or "Both"). Hovering an element in the list highlights it directly in the Game view.

Every row in the list has an **eye** button that selects the element, switches the Scene view to 2D and frames it.

In the settings window, you are able to customize the highlight colors and select layers and tags to ignore, enhancing your workflow and focus on the elements that matter most to your project.

## Contributing

Contributions to the **UI Element Highlighter Tool** are welcome! If you have suggestions for improvements or new features, feel free to [create an issue](https://github.com/Kjub/UI-Element-Highlighter-Tool/issues) or [submit a pull request](https://github.com/Kjub/UI-Element-Highlighter-Tool/pulls) on GitHub.

## License

This project is licensed under the **GNU General Public License v3.0** - see the [LICENSE](https://github.com/Kjub/UI-Element-Highlighter-Tool/blob/main/LICENSE) file for details.

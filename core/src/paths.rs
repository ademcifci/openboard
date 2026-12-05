//! Default paths for the SQLite store on each platform.

use std::path::PathBuf;

/// Folder that holds app data (Application Support on macOS, Local AppData on Windows, XDG on Linux).
pub fn data_root() -> PathBuf {
    #[cfg(target_os = "macos")]
    {
        return home_dir().join("Library").join("Application Support");
    }
    #[cfg(target_os = "windows")]
    {
        if let Some(local) = std::env::var_os("LOCALAPPDATA") {
            return PathBuf::from(local);
        }
        home_dir().join("AppData").join("Local")
    }
    #[cfg(not(any(target_os = "macos", target_os = "windows")))]
    {
        if let Some(xdg) = std::env::var_os("XDG_DATA_HOME") {
            return PathBuf::from(xdg);
        }
        return home_dir().join(".local").join("share");
    }
}

/// The same file the Mac app uses, on a path native to this OS.
pub fn default_store_path() -> PathBuf {
    data_root().join("OpenBoard").join("OpenBoard.sqlite")
}

fn home_dir() -> PathBuf {
    if let Ok(home) = std::env::var("HOME") {
        return PathBuf::from(home);
    }
    if let Ok(profile) = std::env::var("USERPROFILE") {
        return PathBuf::from(profile);
    }
    PathBuf::new()
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn default_store_ends_with_openboard_sqlite() {
        let path = default_store_path();
        assert_eq!(path.file_name().and_then(|name| name.to_str()), Some("OpenBoard.sqlite"));
        assert!(
            path.parent().is_some_and(|parent| parent.file_name().and_then(|name| name.to_str()) == Some("OpenBoard"))
        );
    }

    #[cfg(target_os = "windows")]
    #[test]
    fn windows_default_store_under_local_app_data() {
        let root = std::env::temp_dir().join(format!("openboard-paths-{}", std::process::id()));
        let _ = std::fs::remove_dir_all(&root);
        std::fs::create_dir_all(&root).unwrap();
        let previous = std::env::var_os("LOCALAPPDATA");
        // SAFETY: test serializes env mutation; no other threads in `cargo test` workers for this module.
        unsafe { std::env::set_var("LOCALAPPDATA", &root) };
        let path = default_store_path();
        if let Some(previous) = previous {
            unsafe { std::env::set_var("LOCALAPPDATA", previous) };
        } else {
            unsafe { std::env::remove_var("LOCALAPPDATA") };
        }
        let _ = std::fs::remove_dir_all(&root);
        assert_eq!(
            path,
            root.join("OpenBoard").join("OpenBoard.sqlite")
        );
    }

    #[cfg(target_os = "macos")]
    #[test]
    fn macos_default_store_under_application_support() {
        let home = home_dir();
        let path = default_store_path();
        assert_eq!(path, home.join("Library/Application Support/OpenBoard/OpenBoard.sqlite"));
    }
}
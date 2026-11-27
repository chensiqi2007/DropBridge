#![windows_subsystem = "windows"]

use eframe::egui;
use serde::Deserialize;
use std::fs;
use std::path::{Path, PathBuf};
use std::process::Command;
use std::time::{Duration, Instant};

fn default_true() -> bool {
    true
}

#[derive(Debug, Clone, Default, Deserialize)]
#[serde(rename_all = "camelCase")]
struct HistoryItem {
    dir: String,
    name: String,
    path: String,
    bytes: u64,
    time: String,
}

#[derive(Debug, Clone, Default, Deserialize)]
#[serde(rename_all = "camelCase")]
struct StatusSnapshot {
    running: bool,
    status_text: String,
    device_name: String,
    received_folder: String,
    #[allow(dead_code)]
    log_directory: String,
    beacon: bool,
    still_copy: bool,
    #[serde(default = "default_true")]
    notify_sound: bool,
    #[serde(default = "default_true")]
    notify_toast: bool,
    #[serde(default = "default_true")]
    popup_photo: bool,
    #[serde(default = "default_true")]
    popup_file: bool,
    #[serde(default)]
    auto_open_photo: bool,
    #[serde(default)]
    auto_open_file: bool,
    #[serde(default)]
    auto_open_folder_photo: bool,
    #[serde(default)]
    auto_open_folder_file: bool,
    #[serde(default)]
    history: Vec<HistoryItem>,
    autostart: bool,
    send_to: bool,
    receive_mode: String,
    #[serde(default)]
    media_format: String,
    #[serde(default)]
    ble_hashes: String,
    #[serde(default)]
    my_identifiers: String,
    apple_identity_present: bool,
    contact_count: u32,
    adapter_name: String,
    adapter_pid: String,
    device_id: String,
    driver_service: String,
    winusb_bound: bool,
    target_is_up: bool,
    would_lose_all_network: bool,
    pid: u32,
}

#[derive(PartialEq, Eq, Clone, Copy)]
enum NavTab {
    Home,
    Send,
    ReceiveSettings,
    Contacts,
    Driver,
    About,
}

#[derive(PartialEq, Eq, Clone, Copy)]
enum ThemeMode {
    System,
    Light,
    Dark,
}

struct DropBridgeApp {
    root: PathBuf,
    data_dir: PathBuf,
    tab: NavTab,
    theme: ThemeMode,
    status: StatusSnapshot,
    last_poll: Instant,
    name_input: String,
    name_dirty: bool,
    contact_input: String,
    my_id_input: String,
    my_id_dirty: bool,
    driver_ack: bool,
    toast_msg: String,
}

impl DropBridgeApp {
    fn new(cc: &eframe::CreationContext<'_>, root: PathBuf, data_dir: PathBuf) -> Self {
        install_chinese_font(&cc.egui_ctx);
        apply_modern_style(&cc.egui_ctx, ThemeMode::System);
        let status = read_status(&data_dir);
        let name_input = if status.device_name.is_empty() {
            "DropBridge".to_string()
        } else {
            status.device_name.clone()
        };
        let my_id_input = status.my_identifiers.clone();
        Self {
            root,
            data_dir,
            tab: NavTab::Home,
            theme: ThemeMode::System,
            status,
            last_poll: Instant::now() - Duration::from_secs(5),
            name_input,
            name_dirty: false,
            contact_input: String::new(),
            my_id_input,
            my_id_dirty: false,
            driver_ack: false,
            toast_msg: String::new(),
        }
    }

    fn supervisor_exe(&self) -> PathBuf {
        for candidate in &[
            self.root.join("DropBridge.exe"),
            self.root.join("backend").join("DropBridge.exe"),
            self.root
                .join("build")
                .join("supervisor")
                .join("Release")
                .join("DropBridge.exe"),
        ] {
            if candidate.exists() {
                return candidate.clone();
            }
        }
        self.root.join("DropBridge.exe")
    }

    fn send_ui_cmd(&mut self, query: &str) {
        let exe = self.supervisor_exe();
        if !exe.exists() {
            self.toast_msg = format!("未找到 {:?}", exe);
            return;
        }
        let uri = format!("dropbridge://ui?{}", query);
        let _ = Command::new(&exe).arg(uri).spawn();
        self.last_poll = Instant::now() - Duration::from_secs(5);
    }

    fn set_receive_pref(&mut self, key: &str, val: bool) {
        self.send_ui_cmd(&format!(
            "cmd=set_receive_pref&key={}&val={}",
            key,
            if val { "true" } else { "false" }
        ));
    }

    fn launch_send(&mut self, files: &[String]) {
        let exe = self.supervisor_exe();
        if !exe.exists() {
            self.toast_msg = format!("未找到 {:?}", exe);
            return;
        }
        let mut cmd = Command::new(&exe);
        cmd.arg("--send");
        for f in files {
            cmd.arg(f);
        }
        let _ = cmd.spawn();
    }

    fn run_driver_action(&mut self, arg: &str) {
        let exe = self.supervisor_exe();
        if !exe.exists() {
            self.toast_msg = format!("未找到 {:?}", exe);
            return;
        }
        let log = self.data_dir.join("logs").join("driver-install.txt");
        let _ = Command::new(&exe)
            .arg(arg)
            .arg("--root")
            .arg(&self.root)
            .arg("--log")
            .arg(&log)
            .spawn();
        self.toast_msg = "已发起驱动操作，请按系统管理员提示确认。".to_string();
    }

    fn ensure_backend_silent(&mut self) {
        let exe = self.supervisor_exe();
        if exe.exists() {
            let _ = Command::new(&exe)
                .arg("--silent")
                .arg("--root")
                .arg(&self.root)
                .arg("--data")
                .arg(&self.data_dir)
                .spawn();
            self.toast_msg = "正在后台启动托盘服务…".to_string();
        }
    }
}

impl eframe::App for DropBridgeApp {
    fn update(&mut self, ctx: &egui::Context, _frame: &mut eframe::Frame) {
        if self.last_poll.elapsed() >= Duration::from_millis(800) {
            self.last_poll = Instant::now();
            self.status = read_status(&self.data_dir);
            if !self.name_dirty && !self.status.device_name.is_empty() {
                self.name_input = self.status.device_name.clone();
            }
            if !self.my_id_dirty && !self.status.my_identifiers.is_empty() {
                self.my_id_input = self.status.my_identifiers.clone();
            }
        }
        ctx.request_repaint_after(Duration::from_millis(900));

        let dropped: Vec<String> = ctx.input(|i| {
            i.raw
                .dropped_files
                .iter()
                .filter_map(|f| f.path.as_ref().map(|p| p.to_string_lossy().to_string()))
                .collect()
        });
        if !dropped.is_empty() {
            self.launch_send(&dropped);
        }

        // Left navigation sidebar
        egui::SidePanel::left("nav_panel")
            .resizable(false)
            .exact_width(164.0)
            .show(ctx, |ui| {
                ui.add_space(12.0);
                ui.horizontal(|ui| {
                    ui.add_space(6.0);
                    let dot_color = if self.status.running {
                        egui::Color32::from_rgb(34, 197, 94)
                    } else {
                        egui::Color32::from_rgb(234, 179, 8)
                    };
                    let (rect, _) =
                        ui.allocate_exact_size(egui::vec2(10.0, 10.0), egui::Sense::hover());
                    ui.painter().circle_filled(rect.center(), 4.5, dot_color);
                    ui.heading("DropBridge");
                });
                ui.add_space(14.0);

                nav_item(ui, &mut self.tab, NavTab::Home, "  首页概览");
                nav_item(ui, &mut self.tab, NavTab::Send, "  发送文件");
                nav_item(ui, &mut self.tab, NavTab::ReceiveSettings, "  接收与设置");
                nav_item(ui, &mut self.tab, NavTab::Contacts, "  联系人验证");
                nav_item(ui, &mut self.tab, NavTab::Driver, "  安装与驱动");
                nav_item(ui, &mut self.tab, NavTab::About, "  关于本机");

                ui.with_layout(egui::Layout::bottom_up(egui::Align::LEFT), |ui| {
                    ui.add_space(10.0);
                    if ui.button("完全退出服务").clicked() {
                        self.send_ui_cmd("cmd=exit");
                        ctx.send_viewport_cmd(egui::ViewportCommand::Close);
                    }
                    ui.add_space(6.0);
                    ui.horizontal(|ui| {
                        let label = match self.theme {
                            ThemeMode::System => "主题：跟随系统",
                            ThemeMode::Light => "主题：浅色",
                            ThemeMode::Dark => "主题：深色",
                        };
                        if ui.button(label).clicked() {
                            self.theme = match self.theme {
                                ThemeMode::System => ThemeMode::Light,
                                ThemeMode::Light => ThemeMode::Dark,
                                ThemeMode::Dark => ThemeMode::System,
                            };
                            apply_modern_style(ctx, self.theme);
                        }
                    });
                    ui.add_space(4.0);
                });
            });

        egui::TopBottomPanel::bottom("status_footer").show(ctx, |ui| {
            ui.add_space(4.0);
            ui.horizontal(|ui| {
                if !self.toast_msg.is_empty() {
                    ui.label(&self.toast_msg);
                } else {
                    ui.weak("关闭此窗口后，DropBridge 仍会在系统托盘静默运行（左键托盘可呼出快捷小窗）。");
                }
            });
            ui.add_space(4.0);
        });

        egui::CentralPanel::default().show(ctx, |ui| {
            egui::ScrollArea::vertical().show(ui, |ui| {
                ui.add_space(6.0);
                match self.tab {
                    NavTab::Home => self.ui_home(ui),
                    NavTab::Send => self.ui_send(ui),
                    NavTab::ReceiveSettings => self.ui_receive_settings(ui),
                    NavTab::Contacts => self.ui_contacts(ui),
                    NavTab::Driver => self.ui_driver(ui),
                    NavTab::About => self.ui_about(ui),
                }
                ui.add_space(4.0);
            if self.status.pid != 0 && !self.status.beacon {
                ui.horizontal(|ui| {
                    ui.colored_label(
                        egui::Color32::from_rgb(234, 88, 12),
                        "⚠ 蓝牙 Beacon 当前已关闭，iPhone 可能搜不到电脑",
                    );
                    if ui.button("立即开启").clicked() {
                        self.send_ui_cmd("cmd=beacon_on");
                        self.toast_msg = "已开启蓝牙 Beacon 广播。".to_string();
                    }
                });
                ui.add_space(4.0);
            }
            ui.add_space(4.0);
            });
        });
    }
}

fn nav_item(ui: &mut egui::Ui, current: &mut NavTab, target: NavTab, text: &str) {
    let selected = *current == target;
    let btn = egui::Button::new(text)
        .min_size(egui::vec2(146.0, 32.0))
        .selected(selected);
    if ui.add(btn).clicked() {
        *current = target;
    }
    ui.add_space(4.0);
}

fn card(ui: &mut egui::Ui, title: &str, add_contents: impl FnOnce(&mut egui::Ui)) {
    egui::Frame::group(ui.style())
        .rounding(egui::Rounding::same(10.0))
        .inner_margin(egui::Margin::same(14.0))
        .show(ui, |ui| {
            ui.set_min_width(ui.available_width());
            if !title.is_empty() {
                ui.strong(title);
                ui.add_space(6.0);
            }
            add_contents(ui);
        });
    ui.add_space(10.0);
}

impl DropBridgeApp {
    fn ui_home(&mut self, ui: &mut egui::Ui) {
        card(ui, "运行状态", |ui| {
            let status_line = if self.status.status_text.is_empty() {
                "托盘服务未运行或正在初始化".to_string()
            } else {
                self.status.status_text.clone()
            };
            let color = if self.status.running {
                egui::Color32::from_rgb(22, 163, 74)
            } else {
                egui::Color32::from_rgb(217, 119, 6)
            };
            ui.colored_label(color, egui::RichText::new(status_line).size(15.0).strong());
            ui.add_space(4.0);
            ui.label(format!(
                "设备名称：{}   |   专用网卡：{}",
                if self.status.device_name.is_empty() {
                    "DropBridge"
                } else {
                    &self.status.device_name
                },
                if self.status.winusb_bound {
                    "WinUSB 已就绪"
                } else if self.status.adapter_name.is_empty() {
                    "未检测到受支持网卡"
                } else {
                    "尚未绑定 WinUSB"
                }
            ));
            ui.add_space(4.0);
            if self.status.pid != 0 && !self.status.beacon {
                ui.horizontal(|ui| {
                    ui.colored_label(
                        egui::Color32::from_rgb(234, 88, 12),
                        "⚠ 蓝牙 Beacon 当前已关闭，iPhone 可能搜不到电脑",
                    );
                    if ui.button("立即开启").clicked() {
                        self.send_ui_cmd("cmd=beacon_on");
                        self.toast_msg = "已开启蓝牙 Beacon 广播。".to_string();
                    }
                });
                ui.add_space(4.0);
            }
            ui.add_space(4.0);
            ui.horizontal_wrapped(|ui| {
                if self.status.pid == 0 {
                    if ui.button("后台启动托盘服务").clicked() {
                        self.ensure_backend_silent();
                    }
                } else {
                    if ui.button("唤醒附近 iPhone（BLE 脉冲）").clicked() {
                        self.send_ui_cmd("cmd=pulse_beacon");
                        self.toast_msg =
                            "已发送 BLE 唤醒脉冲，请重新打开 iPhone 隔空投送面板。".to_string();
                    }
                    if ui.button("重新启动后端").clicked() {
                        self.send_ui_cmd("cmd=restart");
                    }
                    if ui.button("重置链路").clicked() {
                        self.send_ui_cmd("cmd=reset");
                    }
                }
                if ui.button("打开接收文件夹").clicked() {
                    self.send_ui_cmd("cmd=open_received");
                }
                if ui.button("打开日志").clicked() {
                    self.send_ui_cmd("cmd=open_logs");
                }
            });
        });

        card(ui, "最近传输记录（点击可直接打开）", |ui| {
            if self.status.history.is_empty() {
                ui.weak("暂无本次会话的收发记录。用 iPhone 向 DropBridge 投送文件或从左侧「发送文件」开始。");
            } else {
                for item in &self.status.history {
                    let size_txt = format_bytes(item.bytes);
                    let label = format!("[{}]  {}   ({})  ·  {}", item.dir, item.name, size_txt, item.time);
                    if ui.selectable_label(false, label).clicked() {
                        let _ = Command::new("explorer.exe").arg(&item.path).spawn();
                    }
                }
            }
        });
    }

    fn ui_send(&mut self, ui: &mut egui::Ui) {
        card(ui, "发送文件到 iPhone（电脑 → 手机）", |ui| {
            ui.label("请将 iPhone 隔空投送临时设为「所有人（10 分钟）」（或配置匹配的联系人证书）。");
            ui.add_space(10.0);

            egui::Frame::none()
                .fill(ui.visuals().faint_bg_color)
                .stroke(egui::Stroke::new(1.5_f32, ui.visuals().selection.bg_fill))
                .rounding(egui::Rounding::same(12.0))
                .inner_margin(egui::Margin::same(26.0))
                .show(ui, |ui| {
                    ui.set_min_width(ui.available_width());
                    ui.vertical_centered(|ui| {
                        ui.label(
                            egui::RichText::new("将文件直接拖放到本窗口任意位置即可开始发送")
                                .size(15.0)
                                .strong(),
                        );
                        ui.add_space(10.0);
                        ui.horizontal(|ui| {
                            if ui.button("选择文件并发送…").clicked() {
                                if let Some(paths) = rfd::FileDialog::new().pick_files() {
                                    let strs: Vec<String> = paths
                                        .into_iter()
                                        .map(|p| p.to_string_lossy().to_string())
                                        .collect();
                                    self.launch_send(&strs);
                                }
                            }
                            if ui.button("打开设备发现窗口").clicked() {
                                self.launch_send(&[]);
                            }
                        });
                    });
                });
        });
    }

    fn ui_receive_settings(&mut self, ui: &mut egui::Ui) {
        card(ui, "收到文件后的提示与自动操作（照片与文件分开设置）", |ui| {
            ui.columns(2, |cols| {
                cols[0].strong("照片（JPG / PNG / HEIC 等）");
                cols[0].add_space(4.0);
                let mut pp = self.status.popup_photo;
                if cols[0].checkbox(&mut pp, "屏幕中央弹出提示卡片").changed() {
                    self.set_receive_pref("popupPhoto", pp);
                }
                let mut aop = self.status.auto_open_photo;
                if cols[0].checkbox(&mut aop, "收到后直接打开照片").changed() {
                    self.set_receive_pref("autoOpenPhoto", aop);
                }
                let mut aofp = self.status.auto_open_folder_photo;
                if cols[0].checkbox(&mut aofp, "收到后自动打开文件夹").changed() {
                    self.set_receive_pref("autoOpenFolderPhoto", aofp);
                }

                cols[1].strong("其他文件（PDF / 压缩包 / 文档等）");
                cols[1].add_space(4.0);
                let mut pf = self.status.popup_file;
                if cols[1].checkbox(&mut pf, "屏幕中央弹出提示卡片").changed() {
                    self.set_receive_pref("popupFile", pf);
                }
                let mut aof = self.status.auto_open_file;
                if cols[1].checkbox(&mut aof, "收到后直接打开文件").changed() {
                    self.set_receive_pref("autoOpenFile", aof);
                }
                let mut aoff = self.status.auto_open_folder_file;
                if cols[1].checkbox(&mut aoff, "收到后自动打开文件夹").changed() {
                    self.set_receive_pref("autoOpenFolderFile", aoff);
                }
            });
            ui.add_space(4.0);
            ui.weak("安全提示：.exe / .bat / .ps1 等可执行类型永不自动打开；同批超过 5 个文件只自动打开第 1 个。");

            ui.add_space(6.0);
            ui.separator();
            ui.add_space(4.0);
            let mut notify_sound = self.status.notify_sound;
            if ui.checkbox(&mut notify_sound, "收到文件时播放提示音").changed() {
                self.send_ui_cmd(if notify_sound {
                    "cmd=notify_sound_on"
                } else {
                    "cmd=notify_sound_off"
                });
            }
            let mut notify_toast = self.status.notify_toast;
            if ui
                .checkbox(&mut notify_toast, "收到文件时显示右下角系统通知（含图片复制按钮）")
                .changed()
            {
                self.send_ui_cmd(if notify_toast {
                    "cmd=notify_toast_on"
                } else {
                    "cmd=notify_toast_off"
                });
            }
            let mut still = self.status.still_copy;
            if ui
                .checkbox(&mut still, "收到实况照片时自动生成 -still.jpg 静图副本")
                .changed()
            {
                self.send_ui_cmd(if still {
                    "cmd=still_on"
                } else {
                    "cmd=still_off"
                });
            }
        });

        card(ui, "隔空投送与系统集成", |ui| {
            ui.horizontal(|ui| {
                ui.label("设备名称：");
                if ui.text_edit_singleline(&mut self.name_input).changed() {
                    self.name_dirty = true;
                }
                if ui.button("应用").clicked() {
                    let encoded = url_encode(&self.name_input);
                    self.name_dirty = false;
                    self.send_ui_cmd(&format!("cmd=rename&name={}", encoded));
                }
            });
            ui.add_space(4.0);
            ui.horizontal(|ui| {
                ui.label(format!(
                    "接收目录：{}",
                    if self.status.received_folder.is_empty() {
                        "data\\received"
                    } else {
                        &self.status.received_folder
                    }
                ));
                if ui.button("更改…").clicked() {
                    if let Some(dir) = rfd::FileDialog::new().pick_folder() {
                        let encoded = url_encode(&dir.to_string_lossy());
                        self.send_ui_cmd(&format!("cmd=set_folder&folder={}", encoded));
                    }
                }
            });
            ui.add_space(4.0);
            let mut beacon = self.status.beacon;
            if ui
                .checkbox(&mut beacon, "开启蓝牙 Beacon 广播（帮 iPhone 更快发现电脑）")
                .changed()
            {
                self.send_ui_cmd(if beacon {
                    "cmd=beacon_on"
                } else {
                    "cmd=beacon_off"
                });
            }
            let mut autostart = self.status.autostart;
            if ui
                .checkbox(
                    &mut autostart,
                    "开机自启动（静默运行：不出现主界面，仅在系统托盘后台待命）",
                )
                .changed()
            {
                self.send_ui_cmd(if autostart {
                    "cmd=autostart_on"
                } else {
                    "cmd=autostart_off"
                });
            }
            let mut send_to = self.status.send_to;
            if ui
                .checkbox(&mut send_to, "添加到资源管理器右键「发送到」菜单")
                .changed()
            {
                self.send_ui_cmd(if send_to {
                    "cmd=sendto_on"
                } else {
                    "cmd=sendto_off"
                });
            }
        });
    }

    fn ui_contacts(&mut self, ui: &mut egui::Ui) {
        card(ui, "我的 Apple ID 标识（BLE 唤醒哈希）", |ui| {
            ui.label("填写您的 Apple ID 邮箱或手机号（11 位大陆手机号自动补全 +86，多个用逗号分隔）。保存后写入蓝牙广播，帮助「仅限联系人」模式下的 iPhone 发现本机。");
            ui.add_space(4.0);
            ui.horizontal(|ui| {
                if ui.text_edit_singleline(&mut self.my_id_input).changed() {
                    self.my_id_dirty = true;
                }
                if ui.button("保存并刷新广播").clicked() {
                    let encoded = url_encode(self.my_id_input.trim());
                    self.my_id_dirty = false;
                    self.send_ui_cmd(&format!("cmd=set_my_ids&ids={}", encoded));
                    self.toast_msg = "已更新本机 BLE 唤醒哈希并重启蓝牙广播。".to_string();
                }
            });
            if !self.status.ble_hashes.is_empty() {
                ui.label(format!("当前 BLE 广播哈希前缀：{}", self.status.ble_hashes));
            }
        });

        card(ui, "接收策略与媒体格式", |ui| {
            let is_auto = self.status.receive_mode == "auto"
                || self.status.receive_mode == "everyone"
                || self.status.receive_mode.is_empty();
            let is_ask = self.status.receive_mode == "ask";
            let is_contacts = self.status.receive_mode == "contacts";
            if ui.radio(is_auto, "所有人（自动接收并保存）").clicked() {
                self.send_ui_cmd("cmd=set_receive_mode&mode=auto");
            }
            if ui.radio(is_ask, "所有人（接收前弹窗询问确认）").clicked() {
                self.send_ui_cmd("cmd=set_receive_mode&mode=ask");
            }
            ui.add_enabled_ui(self.status.apple_identity_present, |ui| {
                if ui
                    .radio(is_contacts, "仅限联系人（仅接收信任联系人列表发来的文件）")
                    .clicked()
                {
                    self.send_ui_cmd("cmd=set_receive_mode&mode=contacts");
                }
            });

            ui.add_space(6.0);
            ui.separator();
            ui.add_space(4.0);
            let is_original = self.status.media_format == "original";
            ui.label("照片与视频格式偏好：");
            ui.horizontal(|ui| {
                if ui
                    .radio(!is_original, "兼容格式（推荐：自动转为 JPEG / H.264）")
                    .clicked()
                {
                    self.send_ui_cmd("cmd=set_media_format&format=compatible");
                }
                if ui
                    .radio(is_original, "原始格式（保留 iPhone 原片 HEIC / HEVC）")
                    .clicked()
                {
                    self.send_ui_cmd("cmd=set_media_format&format=original");
                }
            });
        });

        card(ui, "Apple 身份证书与信任联系人", |ui| {
            if self.status.apple_identity_present {
                ui.colored_label(
                    egui::Color32::from_rgb(22, 163, 74),
                    "✓ 已导入 Apple 身份证书（接收和发送均会附带签名记录）",
                );
                if ui.button("清除已导入证书").clicked() {
                    self.send_ui_cmd("cmd=clear_identity");
                    self.toast_msg = "已清除 Apple 身份证书。".to_string();
                }
            } else {
                ui.colored_label(
                    egui::Color32::from_rgb(217, 119, 6),
                    "未导入 Apple 身份证书（请从 Mac 导出 certificate.der、key.pk8.der、validation_record.cms）",
                );
                if ui.button("选择证书文件夹并导入…").clicked() {
                    if let Some(dir) = rfd::FileDialog::new().pick_folder() {
                        let encoded = url_encode(&dir.to_string_lossy());
                        self.send_ui_cmd(&format!("cmd=import_identity&dir={}", encoded));
                        self.toast_msg = "已提交导入证书请求。".to_string();
                    }
                }
            }
            ui.add_space(6.0);
            ui.separator();
            ui.add_space(4.0);
            ui.label(format!("当前已保存信任联系人哈希：{} 条", self.status.contact_count));
            ui.horizontal(|ui| {
                ui.label("手机号 / Apple ID 邮箱：");
                ui.text_edit_singleline(&mut self.contact_input);
                if ui.button("添加").clicked() && !self.contact_input.trim().is_empty() {
                    let encoded = url_encode(self.contact_input.trim());
                    self.send_ui_cmd(&format!("cmd=add_contact&contact={}", encoded));
                    self.contact_input.clear();
                    self.toast_msg = "已添加信任联系人哈希。".to_string();
                }
                if ui.button("清空").clicked() {
                    self.send_ui_cmd("cmd=clear_contacts");
                    self.toast_msg = "已清空信任联系人。".to_string();
                }
            });
        });
    }

    fn ui_driver(&mut self, ui: &mut egui::Ui) {
        card(ui, "专用无线网卡识别", |ui| {
            if self.status.adapter_name.is_empty() {
                ui.colored_label(
                    egui::Color32::from_rgb(217, 119, 6),
                    "未检测到受支持的网卡（仅支持 RTL8821CU 0bda:c820 或 RTL8811CU 0bda:c811）。",
                );
                ui.label("DropBridge 不会改动您电脑上的其他无线或有线网卡。请直插主板后置 USB 口。");
            } else {
                ui.label(format!(
                    "识别型号：{} ({})",
                    self.status.adapter_name, self.status.adapter_pid
                ));
                ui.label(format!("实例 ID ：{}", self.status.device_id));
                ui.label(format!(
                    "当前驱动：{}",
                    if self.status.driver_service.is_empty() {
                        "无"
                    } else {
                        &self.status.driver_service
                    }
                ));
            }
        });

        if !self.status.adapter_name.is_empty() && !self.status.winusb_bound {
            card(ui, "绑定 WinUSB 驱动（首次使用）", |ui| {
                if self.status.would_lose_all_network {
                    ui.colored_label(
                        egui::Color32::from_rgb(220, 38, 38),
                        "⚠ 高危警告：该网卡当前正在联网，且未检测到其他已连接网络！绑定后将无法连普通 Wi-Fi，继续操作会导致断网。",
                    );
                } else if self.status.target_is_up {
                    ui.colored_label(
                        egui::Color32::from_rgb(217, 119, 6),
                        "注意：该网卡当前处于已连接状态；绑定后将专用于 DropBridge，电脑会改用其他网络。",
                    );
                } else {
                    ui.colored_label(
                        egui::Color32::from_rgb(22, 163, 74),
                        "✓ 该网卡当前未用于上网，绑定不会影响电脑现有网络。",
                    );
                }
                ui.add_space(6.0);
                ui.checkbox(
                    &mut self.driver_ack,
                    "我已知晓绑定后该网卡将专用于 DropBridge，且随时可一键恢复原厂 Wi-Fi 驱动",
                );
                ui.add_space(4.0);
                ui.add_enabled_ui(self.driver_ack, |ui| {
                    if ui.button("一键安装 WinUSB 驱动").clicked() {
                        self.run_driver_action("--install-driver");
                    }
                });
            });
        } else if self.status.winusb_bound {
            card(ui, "驱动状态：已绑定 WinUSB", |ui| {
                ui.label("如需让该 USB 网卡重新连接普通 Wi-Fi，可随时一键恢复。");
                ui.add_space(4.0);
                if ui.button("一键恢复原厂 Wi-Fi 驱动").clicked() {
                    self.run_driver_action("--restore-driver");
                }
            });
        }
    }

    fn ui_about(&mut self, ui: &mut egui::Ui) {
        card(ui, "关于 DropBridge", |ui| {
            ui.label("DropBridge — Windows 原生双向隔空投送（AirDrop）客户端");
            ui.label("支持芯片：RTL8821CU (0bda:c820) / RTL8811CU (0bda:c811)");
            ui.add_space(4.0);
            ui.weak("不使用 WSL2 或虚拟机 · 不要求 iPhone 安装任何应用 · 不影响电脑原有 Wi-Fi。");
            ui.add_space(4.0);
            if self.status.pid != 0 && !self.status.beacon {
                ui.horizontal(|ui| {
                    ui.colored_label(
                        egui::Color32::from_rgb(234, 88, 12),
                        "⚠ 蓝牙 Beacon 当前已关闭，iPhone 可能搜不到电脑",
                    );
                    if ui.button("立即开启").clicked() {
                        self.send_ui_cmd("cmd=beacon_on");
                        self.toast_msg = "已开启蓝牙 Beacon 广播。".to_string();
                    }
                });
                ui.add_space(4.0);
            }
            ui.add_space(4.0);
            ui.label("开源组件：本仓库原创代码采用 MIT 许可证；底层协议组件包含 WinAWDL (MIT)、OWL (GPL-3.0)、devourer (GPL-2.0) 与 lwIP (BSD)。");
        });
    }
}

fn format_bytes(bytes: u64) -> String {
    if bytes >= 1048576 {
        format!("{:.1} MB", bytes as f64 / 1048576.0)
    } else if bytes >= 1024 {
        format!("{} KB", (bytes / 1024).max(1))
    } else {
        format!("{} B", bytes)
    }
}

fn apply_modern_style(ctx: &egui::Context, mode: ThemeMode) {
    let dark = match mode {
        ThemeMode::Dark => true,
        ThemeMode::Light => false,
        ThemeMode::System => system_prefers_dark(),
    };
    let mut visuals = if dark {
        egui::Visuals::dark()
    } else {
        egui::Visuals::light()
    };
    if dark {
        visuals.panel_fill = egui::Color32::from_rgb(28, 28, 30);
        visuals.window_fill = egui::Color32::from_rgb(44, 44, 46);
        visuals.faint_bg_color = egui::Color32::from_rgb(38, 38, 42);
        visuals.widgets.noninteractive.bg_fill = egui::Color32::from_rgb(44, 44, 46);
        visuals.widgets.noninteractive.bg_stroke =
            egui::Stroke::new(1.0_f32, egui::Color32::from_rgb(56, 56, 58));
        visuals.widgets.inactive.bg_fill = egui::Color32::from_rgb(58, 58, 60);
        visuals.widgets.hovered.bg_fill = egui::Color32::from_rgb(72, 72, 74);
        visuals.selection.bg_fill = egui::Color32::from_rgb(10, 132, 255);
    } else {
        visuals.panel_fill = egui::Color32::from_rgb(245, 245, 247);
        visuals.window_fill = egui::Color32::WHITE;
        visuals.faint_bg_color = egui::Color32::from_rgb(236, 236, 239);
        visuals.widgets.noninteractive.bg_fill = egui::Color32::WHITE;
        visuals.widgets.noninteractive.bg_stroke =
            egui::Stroke::new(1.0_f32, egui::Color32::from_rgb(229, 229, 234));
        visuals.widgets.inactive.bg_fill = egui::Color32::from_rgb(232, 232, 237);
        visuals.widgets.hovered.bg_fill = egui::Color32::from_rgb(220, 220, 226);
        visuals.selection.bg_fill = egui::Color32::from_rgb(0, 122, 255);
    }
    visuals.widgets.noninteractive.rounding = egui::Rounding::same(12.0);
    visuals.widgets.inactive.rounding = egui::Rounding::same(8.0);
    visuals.widgets.hovered.rounding = egui::Rounding::same(8.0);
    visuals.widgets.active.rounding = egui::Rounding::same(8.0);
    ctx.set_visuals(visuals);

    let mut style = (*ctx.style()).clone();
    style.spacing.item_spacing = egui::vec2(10.0, 7.0);
    style.spacing.button_padding = egui::vec2(12.0, 7.0);
    style.text_styles.insert(
        egui::TextStyle::Body,
        egui::FontId::new(14.0, egui::FontFamily::Proportional),
    );
    style.text_styles.insert(
        egui::TextStyle::Button,
        egui::FontId::new(13.5, egui::FontFamily::Proportional),
    );
    style.text_styles.insert(
        egui::TextStyle::Small,
        egui::FontId::new(12.0, egui::FontFamily::Proportional),
    );
    style.text_styles.insert(
        egui::TextStyle::Heading,
        egui::FontId::new(19.0, egui::FontFamily::Proportional),
    );
    ctx.set_style(style);
}

fn system_prefers_dark() -> bool {
    if let Ok(out) = Command::new("reg")
        .args([
            "query",
            r"HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "/v",
            "AppsUseLightTheme",
        ])
        .output()
    {
        let s = String::from_utf8_lossy(&out.stdout);
        return s.contains("0x0");
    }
    false
}

fn resolve_root() -> PathBuf {
    if let Ok(exe) = std::env::current_exe() {
        if let Some(dir) = exe.parent() {
            if dir.join("backend").exists() || dir.join("data").exists() {
                return dir.to_path_buf();
            }
            if let Some(p1) = dir.parent() {
                if let Some(p2) = p1.parent() {
                    if p2.join("src").exists() {
                        return p2.to_path_buf();
                    }
                }
            }
            return dir.to_path_buf();
        }
    }
    std::env::current_dir().unwrap_or_else(|_| PathBuf::from("."))
}

fn resolve_paths() -> (PathBuf, PathBuf) {
    let mut root_arg: Option<PathBuf> = None;
    let mut data_arg: Option<PathBuf> = None;
    let args: Vec<String> = std::env::args().collect();
    let mut i = 1;
    while i < args.len() {
        if args[i] == "--root" && i + 1 < args.len() {
            root_arg = Some(PathBuf::from(&args[i + 1]));
            i += 2;
        } else if args[i] == "--data" && i + 1 < args.len() {
            data_arg = Some(PathBuf::from(&args[i + 1]));
            i += 2;
        } else {
            i += 1;
        }
    }

    let root = root_arg.unwrap_or_else(resolve_root);
    let data = data_arg.unwrap_or_else(|| {
        if let Some(parent) = root.parent() {
            if parent.file_name().and_then(|n| n.to_str()) == Some("app") {
                if let Some(base) = parent.parent() {
                    return base.join("data");
                }
            }
        }
        let local = root.join("data");
        if is_dir_writable(&local) {
            local
        } else if let Ok(local_app) = std::env::var("LOCALAPPDATA") {
            PathBuf::from(local_app).join("DropBridge").join("data")
        } else {
            local
        }
    });
    (root, data)
}

fn is_dir_writable(dir: &Path) -> bool {
    if fs::create_dir_all(dir).is_err() {
        return false;
    }
    let probe = dir.join(".write-test");
    if fs::write(&probe, b"1").is_ok() {
        let _ = fs::remove_file(&probe);
        true
    } else {
        false
    }
}

fn read_status(data_dir: &Path) -> StatusSnapshot {
    let path = data_dir.join("status.json");
    if let Ok(text) = fs::read_to_string(&path) {
        if let Ok(parsed) = serde_json::from_str::<StatusSnapshot>(&text) {
            return parsed;
        }
    }
    StatusSnapshot::default()
}

fn url_encode(s: &str) -> String {
    let mut out = String::with_capacity(s.len());
    for b in s.as_bytes() {
        let ch = *b as char;
        if ch.is_ascii_alphanumeric() || ch == '-' || ch == '_' || ch == '.' || ch == '~' {
            out.push(ch);
        } else {
            out.push_str(&format!("%{:02X}", b));
        }
    }
    out
}

fn install_chinese_font(ctx: &egui::Context) {
    let mut fonts = egui::FontDefinitions::default();
    for candidate in &[
        r"C:\Windows\Fonts\msyh.ttc",
        r"C:\Windows\Fonts\msyh.ttf",
        r"C:\Windows\Fonts\simhei.ttf",
    ] {
        if let Ok(bytes) = fs::read(candidate) {
            fonts
                .font_data
                .insert("cjk".to_owned(), egui::FontData::from_owned(bytes));
            fonts
                .families
                .entry(egui::FontFamily::Proportional)
                .or_default()
                .insert(0, "cjk".to_owned());
            fonts
                .families
                .entry(egui::FontFamily::Monospace)
                .or_default()
                .push("cjk".to_owned());
            break;
        }
    }
    ctx.set_fonts(fonts);
}

fn main() -> eframe::Result<()> {
    let (root, data_dir) = resolve_paths();
    let options = eframe::NativeOptions {
        viewport: egui::ViewportBuilder::default()
            .with_inner_size([840.0, 600.0])
            .with_min_inner_size([680.0, 480.0]),
        ..Default::default()
    };
    eframe::run_native(
        "DropBridge",
        options,
        Box::new(move |cc| Ok(Box::new(DropBridgeApp::new(cc, root, data_dir)))),
    )
}

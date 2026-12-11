import { avatarUrl } from '../../services/userService.js'
export default function ProfileSummary({ profile }) {
  return <section>{avatarUrl(profile.avatarUrl) && <img className="avatar large" src={avatarUrl(profile.avatarUrl)} alt="Ảnh đại diện" />}
    <h1>{profile.fullName}</h1><p>{profile.email} · {profile.phoneNumber || 'Chưa có số điện thoại'}</p>
    <p>Trạng thái hồ sơ: {profile.isDeleted ? 'Đã xóa' : profile.isActive ? 'Hoạt động' : 'Ngừng hoạt động'}</p></section>
}


import Avatar from '../ui/Avatar.jsx'
export default function ProfileSummary({ profile }) {
  return <section className="bc-profile-summary"><Avatar name={profile.fullName} url={profile.avatarUrl} /><div>
    <h1>{profile.fullName}</h1><p>{profile.email} · {profile.phoneNumber || 'Chưa có số điện thoại'}</p>
    <p>Trạng thái hồ sơ: {profile.isDeleted ? 'Đã xóa' : profile.isActive ? 'Hoạt động' : 'Ngừng hoạt động'}</p></div></section>
}


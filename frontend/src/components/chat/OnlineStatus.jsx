export default function OnlineStatus({ online }) {
  return <p>{online == null ? 'Không xác định kết nối' : online ? 'Đang kết nối Chat' : 'Ngoại tuyến'}</p>
}

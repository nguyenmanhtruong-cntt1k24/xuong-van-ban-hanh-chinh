export function download(data:Blob,name:string){const url=URL.createObjectURL(data),link=document.createElement('a');link.href=url;link.download=name;link.click();setTimeout(()=>URL.revokeObjectURL(url),3000);}
export const norm=(text:string)=>text.normalize('NFD').replace(/[\u0300-\u036f]/g,'').replace(/đ/gi,'d').toLocaleLowerCase('vi');
export const roles:Record<string,string>={quantri:'Quản trị viên',bientap:'Biên tập viên',nguoidung:'Người dùng'};
export const levels:Record<string,string>={LD:'Lãnh đạo ký ban hành',CV:'Chuyên viên soạn thảo',KS:'Người kiểm tra văn bản',VT:'Văn thư, lưu trữ',GV:'Giảng viên, người bồi dưỡng'};

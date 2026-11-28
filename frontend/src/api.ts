let account:number|undefined;
export const setAccount=(id?:number)=>{account=id;};
export async function request(path:string,body?:unknown,signal?:AbortSignal):Promise<Response>{
 const response=await fetch(path,{method:body===undefined?'GET':'POST',credentials:'same-origin',cache:'no-store',signal:signal??AbortSignal.timeout(90000),headers:{...(body===undefined?{}:{'Content-Type':'application/json'}),...(account?{'X-Account-ID':String(account)}:{})},...(body===undefined?{}:{body:JSON.stringify(body)})});
 if(!response.ok){const data=await response.json().catch(()=>({}));if(account&&[401,409].includes(response.status)&&path!=='/api/admin')window.dispatchEvent(new Event('session-expired'));throw Error(data.error||`Yêu cầu thất bại (${response.status}).`);}return response;
}
export async function api<T>(path:string,body?:unknown):Promise<T>{return (await request(path,body)).json();}
export function download(data:Blob,name:string){const url=URL.createObjectURL(data),link=document.createElement('a');link.href=url;link.download=name;link.click();setTimeout(()=>URL.revokeObjectURL(url),3000);}
export const norm=(text:string)=>text.normalize('NFD').replace(/[\u0300-\u036f]/g,'').replace(/đ/gi,'d').toLocaleLowerCase('vi');
export const roles:Record<string,string>={quantri:'Quản trị viên',bientap:'Biên tập viên',nguoidung:'Người dùng'};
export const levels:Record<string,string>={LD:'Lãnh đạo ký ban hành',CV:'Chuyên viên soạn thảo',KS:'Người kiểm tra văn bản',VT:'Văn thư, lưu trữ',GV:'Giảng viên, người bồi dưỡng'};

export type Rule={start:number;end:number;token:string;label:string;mode:'field'|'text'};
export type Block={k:string;t?:string;rows?:string[][];[key:string]:unknown};
export type Template={id:string;cat:string;title:string;summary:string;body:string;levels:string[];tags?:string[];units?:string[];tools?:string;preview:Block[];fieldRules?:Rule[];active?:boolean;deleted?:boolean;version?:number;updatedAt?:string};
export type User={id:number;username:string;name:string;role:'quantri'|'bientap'|'nguoidung';active:boolean};
export type Named={id:number;name:string;count:number};
export type AdminData={users:User[];templates:Template[];trash:Template[];tags:Named[];units:string[];unitRecords:Named[];activities:Record<string,unknown>[];role:string};
export type Range={key:string;start:number;end:number;token:string};
export type Draft={values:Record<string,string>;text:string;context:string;dirty:boolean;blocks:Block[];fieldRanges?:Range[]};
export type Snapshot={templates:Template[];units:string[];state:Record<string,unknown>};
export type Field={key:string;label:string;token:string;start:number;end:number;uncertain?:boolean;manual?:boolean;promptOnly?:boolean};
export type FieldModel={text:string;tokens:Field[];fields:Field[];ignored:Rule[]};
export type FieldAPI={parse:(text:string,options?:{infer?:boolean;rules?:Rule[]})=>FieldModel;fill:(model:FieldModel,values?:Record<string,string>)=>{text:string;ranges:Range[]};source:(item:Template)=>{blocks:Block[];model:FieldModel;bodyModel:FieldModel;fields:Field[]};blockText:(b:Block)=>string;recover:(model:FieldModel,values:Record<string,string>,text:string)=>Range[];validRules:(text:string,rules?:Rule[])=>Rule[];rebaseRules:(before:string,after:string,rules:Rule[])=>Rule[]};
declare global {interface Window{templateFields:FieldAPI}}

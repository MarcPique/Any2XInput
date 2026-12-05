// Local catalogs load with the application, including when Windows is offline.
window.I18n=(()=>{
    let language='es';
    const sources=new WeakMap(),attributes=new WeakMap();
    function text(value){
        const s=String(value??''),catalog=window.AnyLocales[language]||window.AnyLocales.es;
        if(Object.hasOwn(catalog,s))return catalog[s];
        if(s.includes(' · '))return s.split(' · ').map(text).join(' · ');
        const match=s.match(/^(Asignación|Capturar) (\w+)$/);
        if(match)return text(match[1])+' '+match[2];
        return s;
    }
    function apply(root=document.body){
        if(!root)return;
        const skip='script,style,code,pre,[data-user-text],[translate="no"],#testDevice,#liveStatus,#footerState,#engineStatus,#backendText,#pause';
        const walker=document.createTreeWalker(root,NodeFilter.SHOW_TEXT),nodes=[];
        while(walker.nextNode())nodes.push(walker.currentNode);
        for(const node of nodes){
            if(node.parentElement.closest(skip))continue;
            const value=node.nodeValue,old=sources.get(node);
            const source=old&&old.rendered===value?old.source:value;
            const key=source.trim();if(!key)continue;
            const rendered=source.replace(key,text(key));
            if(value!==rendered)node.nodeValue=rendered;
            sources.set(node,{source,rendered});
        }
        for(const el of root.querySelectorAll('[title],[aria-label],[placeholder]')){
            if(el.closest('[data-user-text],[translate="no"]')||el.id==='nickname')continue;
            const values=attributes.get(el)||{};
            for(const name of ['title','aria-label','placeholder']){
                if(!el.hasAttribute(name))continue;
                const value=el.getAttribute(name),old=values[name],source=old&&old.rendered===value?old.source:value,rendered=text(source);
                if(value!==rendered)el.setAttribute(name,rendered);
                values[name]={source,rendered};
            }
            attributes.set(el,values);
        }
    }
    function set(value){
        if(!Object.hasOwn(window.AnyLocales,value))value='es';
        if(value===language)return false;
        language=value;document.documentElement.lang=language;
        window.dispatchEvent(new Event('languagechange'));return true;
    }
    return {text,apply,set,get language(){return language},languages:Object.keys(window.AnyLocales)};
})();
